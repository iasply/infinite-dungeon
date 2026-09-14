using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Dá vida à matriz de uma sala depois que as portas já foram abertas: a borda cresce
    /// pra dentro de forma irregular (overgrow), aparecem paredes soltas no meio da arena
    /// e buracos que o tiro atravessa mas o personagem não.
    ///
    /// Duas regras valem para tudo que é gerado aqui:
    /// 1) o quadrado 8x8 em volta de cada porta é intocável (<see cref="RoomDoorLayout.GetSafeZone"/>);
    /// 2) nenhuma porta pode ficar sem caminho até as outras — todo agrupamento é
    ///    desfeito se selar a sala.
    /// Os inimigos NÃO entram aqui: são a última coisa decidida, sobre o chão que sobrou.
    /// </summary>
    public static class RoomDecorator
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        private const int PlacementAttempts = 40;

        public static void Decorate(int[] tiles, IReadOnlyList<Vector2Int> doorDirections,
            bool isStartRoom, RoomDecorationSettings settings)
        {
            bool[] locked = BuildLockedMask(doorDirections, isStartRoom);
            List<Vector2Int> doorCells = GetDoorCells(doorDirections);

            Overgrow(tiles, locked, settings);

            ScatterClusters(tiles, locked, doorCells, RoomTile.Wall,
                settings.MinWallClusters, settings.MaxWallClusters,
                settings.MinWallClusterCells, settings.MaxWallClusterCells);

            ScatterClusters(tiles, locked, doorCells, RoomTile.Pit,
                settings.MinPits, settings.MaxPits,
                settings.MinPitCells, settings.MaxPitCells);
        }

        /// <summary>
        /// Células que alcançam TODAS as portas da sala a pé — a interseção da
        /// alcançabilidade de cada porta. É a regra de onde um inimigo pode nascer: se ele
        /// não chega em alguma das portas, ele está numa bolha fechada e o jogador nunca
        /// conseguiria matá-lo, deixando as portas trancadas pra sempre.
        ///
        /// Não dá pra deduzir isso de uma porta só: a interseção é verificada porta a
        /// porta justamente para não depender de a sala estar bem conectada.
        /// </summary>
        public static bool[] ComputeReachableFromAllDoors(int[] tiles, IReadOnlyList<Vector2Int> doorDirections)
        {
            var result = new bool[tiles.Length];
            if (doorDirections.Count == 0)
            {
                return result; // sala sem porta: ninguém nasce
            }

            for (int i = 0; i < result.Length; i++)
            {
                result[i] = true;
            }

            foreach (Vector2Int direction in doorDirections)
            {
                bool[] fromDoor = ComputeReachable(tiles, RoomDoorLayout.GetCell(direction));

                for (int i = 0; i < result.Length; i++)
                {
                    result[i] &= fromDoor[i];
                }
            }

            return result;
        }

        /// <summary>
        /// Onde é seguro COLOCAR alguma coisa numa sala já decorada. Três condições, e as
        /// três importam:
        ///
        ///   1. a célula é CHÃO — não parede, não buraco, não porta;
        ///   2. ela é alcançável a pé (<paramref name="reachable"/>), porque o decorador
        ///      cria bolsões de chão legítimo que ninguém consegue pisar;
        ///   3. está fora de <paramref name="excluded"/> — a zona de respiro da porta.
        ///
        /// É a mesma pergunta para o inimigo e para o baú, então a resposta é uma só: um
        /// inimigo numa bolha fechada trancaria as portas para sempre, e um baú numa bolha
        /// fechada seria uma provocação. Duas cópias disso acabariam divergindo.
        /// </summary>
        public static List<Vector2Int> PlaceableCells(int[] tiles, bool[] reachable, RectInt? excluded)
        {
            var cells = new List<Vector2Int>();

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != (int)RoomTile.Floor || !reachable[i])
                {
                    continue;
                }

                var cell = new Vector2Int(i % RoomPreset.Width, i / RoomPreset.Width);

                if (excluded.HasValue && excluded.Value.Contains(cell))
                {
                    continue;
                }

                cells.Add(cell);
            }

            return cells;
        }

        /// <summary>
        /// Células que um personagem alcança a pé a partir de <paramref name="start"/>.
        /// Parede e buraco bloqueiam.
        /// </summary>
        public static bool[] ComputeReachable(int[] tiles, Vector2Int start)
        {
            var reachable = new bool[tiles.Length];
            if (!IsInside(start) || !IsWalkable(tiles, start))
            {
                return reachable;
            }

            var queue = new Queue<Vector2Int>();
            reachable[Index(start)] = true;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();

                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = cell + direction;
                    if (!IsInside(next) || reachable[Index(next)] || !IsWalkable(tiles, next))
                    {
                        continue;
                    }

                    reachable[Index(next)] = true;
                    queue.Enqueue(next);
                }
            }

            return reachable;
        }

        // --- overgrow ---------------------------------------------------------------

        private static void Overgrow(int[] tiles, bool[] locked, RoomDecorationSettings settings)
        {
            // Cada lado cresce pra dentro. Os cantos ficam de fora: a direção seria ambígua.
            for (int x = 1; x < RoomPreset.Width - 1; x++)
            {
                Grow(tiles, locked, settings, new Vector2Int(x, 0), Vector2Int.up);
                Grow(tiles, locked, settings, new Vector2Int(x, RoomPreset.Height - 1), Vector2Int.down);
            }

            for (int y = 1; y < RoomPreset.Height - 1; y++)
            {
                Grow(tiles, locked, settings, new Vector2Int(0, y), Vector2Int.right);
                Grow(tiles, locked, settings, new Vector2Int(RoomPreset.Width - 1, y), Vector2Int.left);
            }
        }

        /// <summary>
        /// Avança da parede de borda pra dentro, um bloco por vez. Cada passo tem a sua
        /// própria chance e só é sorteado se o anterior cresceu — 75%, depois 45%, depois
        /// 25% por padrão. Qualquer obstáculo (porta, zona segura, parede que já existia
        /// no preset) interrompe o crescimento daquela coluna.
        /// </summary>
        private static void Grow(int[] tiles, bool[] locked, RoomDecorationSettings settings,
            Vector2Int origin, Vector2Int inward)
        {
            if (Get(tiles, origin) != (int)RoomTile.Wall)
            {
                return; // a borda ali é porta: não tem parede pra crescer
            }

            float[] chances = settings.OvergrowChances;

            for (int step = 1; step <= chances.Length; step++)
            {
                if (Random.value > chances[step - 1])
                {
                    return;
                }

                Vector2Int cell = origin + inward * step;
                if (!IsInside(cell) || locked[Index(cell)] || Get(tiles, cell) != (int)RoomTile.Floor)
                {
                    return;
                }

                Set(tiles, cell, RoomTile.Wall);
            }
        }

        // --- paredes soltas e buracos -----------------------------------------------

        private static void ScatterClusters(int[] tiles, bool[] locked, List<Vector2Int> doorCells,
            RoomTile fill, int minCount, int maxCount, int minCells, int maxCells)
        {
            int count = Random.Range(minCount, Mathf.Max(minCount, maxCount) + 1);

            for (int i = 0; i < count; i++)
            {
                int size = Random.Range(minCells, Mathf.Max(minCells, maxCells) + 1);
                PlaceCluster(tiles, locked, doorCells, fill, size);
            }
        }

        /// <summary>
        /// Um agrupamento é uma caminhada aleatória a partir de uma célula de chão livre.
        /// Se o resultado desligar alguma porta das outras, ele é desfeito inteiro — é
        /// mais simples (e mais previsível) do que tentar consertar célula a célula.
        /// </summary>
        private static void PlaceCluster(int[] tiles, bool[] locked, List<Vector2Int> doorCells,
            RoomTile fill, int size)
        {
            if (!TryFindFreeCell(tiles, locked, out Vector2Int cursor))
            {
                return;
            }

            var placed = new List<Vector2Int>();

            for (int i = 0; i < size; i++)
            {
                if (!IsInside(cursor))
                {
                    break;
                }

                if (!locked[Index(cursor)] && Get(tiles, cursor) == (int)RoomTile.Floor)
                {
                    Set(tiles, cursor, fill);
                    placed.Add(cursor);
                }

                cursor += Directions[Random.Range(0, Directions.Length)];
            }

            if (placed.Count == 0 || AllDoorsConnected(tiles, doorCells))
            {
                return;
            }

            foreach (Vector2Int cell in placed)
            {
                Set(tiles, cell, RoomTile.Floor);
            }
        }

        private static bool TryFindFreeCell(int[] tiles, bool[] locked, out Vector2Int cell)
        {
            for (int attempt = 0; attempt < PlacementAttempts; attempt++)
            {
                var candidate = new Vector2Int(
                    Random.Range(1, RoomPreset.Width - 1),
                    Random.Range(1, RoomPreset.Height - 1));

                if (!locked[Index(candidate)] && Get(tiles, candidate) == (int)RoomTile.Floor)
                {
                    cell = candidate;
                    return true;
                }
            }

            cell = default;
            return false;
        }

        private static bool AllDoorsConnected(int[] tiles, List<Vector2Int> doorCells)
        {
            if (doorCells.Count < 2)
            {
                return true;
            }

            bool[] reachable = ComputeReachable(tiles, doorCells[0]);

            foreach (Vector2Int door in doorCells)
            {
                if (!reachable[Index(door)])
                {
                    return false;
                }
            }

            return true;
        }

        // --- máscara do que é intocável ---------------------------------------------

        private static bool[] BuildLockedMask(IReadOnlyList<Vector2Int> doorDirections, bool isStartRoom)
        {
            var locked = new bool[RoomPreset.Width * RoomPreset.Height];

            // a borda inteira: é a parede original da sala, o overgrow parte dela.
            for (int x = 0; x < RoomPreset.Width; x++)
            {
                locked[Index(new Vector2Int(x, 0))] = true;
                locked[Index(new Vector2Int(x, RoomPreset.Height - 1))] = true;
            }

            for (int y = 0; y < RoomPreset.Height; y++)
            {
                locked[Index(new Vector2Int(0, y))] = true;
                locked[Index(new Vector2Int(RoomPreset.Width - 1, y))] = true;
            }

            foreach (Vector2Int direction in doorDirections)
            {
                Lock(locked, RoomDoorLayout.GetSafeZone(direction));
            }

            if (isStartRoom)
            {
                // o jogador nasce no centro exato da sala inicial (LevelRuntime.PlacePlayer):
                // sem isto ele pode acordar dentro de uma parede nova ou de um buraco.
                Lock(locked, new RectInt(RoomPreset.Width / 2 - 3, RoomPreset.Height / 2 - 3, 6, 6));
            }

            return locked;
        }

        private static void Lock(bool[] locked, RectInt zone)
        {
            for (int y = zone.yMin; y < zone.yMax; y++)
            {
                for (int x = zone.xMin; x < zone.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (IsInside(cell))
                    {
                        locked[Index(cell)] = true;
                    }
                }
            }
        }

        private static List<Vector2Int> GetDoorCells(IReadOnlyList<Vector2Int> doorDirections)
        {
            var cells = new List<Vector2Int>(doorDirections.Count);
            foreach (Vector2Int direction in doorDirections)
            {
                cells.Add(RoomDoorLayout.GetCell(direction));
            }
            return cells;
        }

        // --- acesso à matriz ---------------------------------------------------------

        private static int Index(Vector2Int cell) => cell.y * RoomPreset.Width + cell.x;

        private static int Get(int[] tiles, Vector2Int cell) => tiles[Index(cell)];

        private static void Set(int[] tiles, Vector2Int cell, RoomTile value) => tiles[Index(cell)] = (int)value;

        private static bool IsInside(Vector2Int cell) =>
            cell.x >= 0 && cell.x < RoomPreset.Width && cell.y >= 0 && cell.y < RoomPreset.Height;

        private static bool IsWalkable(int[] tiles, Vector2Int cell)
        {
            var tile = (RoomTile)Get(tiles, cell);
            return tile == RoomTile.Floor || tile == RoomTile.Door || tile == RoomTile.Enemy;
        }
    }
}
