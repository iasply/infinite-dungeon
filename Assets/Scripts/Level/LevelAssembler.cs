using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Floor;
using ProceduralHappy.Net;
using ProceduralHappy.Room;

namespace ProceduralHappy.Level
{
    /// <summary>
    /// Ponte entre os dois domínios: pega a topologia gerada pelo FloorGenerator (Floor)
    /// e monta o conteúdo de cada sala a partir de RoomPresets (Room), abrindo portas
    /// nas direções conectadas. Nenhum tile de sala é criado do zero aqui.
    /// </summary>
    public class LevelAssembler : MonoBehaviour
    {
        [SerializeField] private FloorGenerator floorGenerator;
        [SerializeField] private RoomPreset startRoomPreset;
        [SerializeField] private RoomPreset[] normalRoomPresets;
        [SerializeField] private RoomDecorationSettings decoration = new RoomDecorationSettings();

        [Tooltip("Chance de o andar ter um baú do tesouro. Um por andar, no máximo.")]
        [Range(0f, 1f)]
        [SerializeField] private float chestChance = 0.75f;

        public Dictionary<Vector2Int, RoomInstance> Rooms { get; private set; }
        public FloorGenerator FloorGenerator => floorGenerator;

        public bool Assemble()
        {
            if (floorGenerator.Cells == null && !floorGenerator.Generate())
            {
                return false;
            }

            var rooms = new Dictionary<Vector2Int, RoomInstance>();
            var chestOptions = new List<(RoomInstance room, List<Vector2Int> cells)>();

            List<Vector2Int> order = floorGenerator.CellOrder;
            // Online é PvP: sem inimigos, sem baú, e as pontas do andar são os lobbies.
            bool online = NetSession.IsOnline;
            int[] enemyCounts = online ? new int[order.Count] : EnemyScaling.BuildRoomEnemyCounts(order.Count);

            for (int i = 0; i < order.Count; i++)
            {
                Vector2Int pos = order[i];
                FloorCell cell = floorGenerator.Cells[pos];

                bool lobby = online && i != 1;
                RoomPreset preset = lobby && startRoomPreset != null ? startRoomPreset : PickPreset(cell.Type);
                if (preset == null)
                {
                    Debug.LogError($"Nenhum preset de sala configurado para o tipo {cell.Type}.");
                    return false;
                }

                int[] tiles = preset.CloneTiles();
                List<Vector2Int> doorDirections = CarveDoors(tiles, pos, cell);

                // A ordem aqui é a regra: primeiro o terreno (overgrow, paredes soltas,
                // buracos), e só depois os inimigos — que assim só podem cair no chão
                // que sobrou, e num pedaço de chão que dá pra alcançar a pé.
                RoomDecorator.Decorate(tiles, doorDirections, cell.Type == FloorCellType.Start || lobby, decoration);

                RectInt? entrySafeZone = null;
                if (i > 0)
                {
                    entrySafeZone = RoomDoorLayout.GetSafeZone(order[i - 1] - pos);
                }

                bool[] reachable = RoomDecorator.ComputeReachableFromAllDoors(tiles, doorDirections);
                ApplyEnemyCount(tiles, enemyCounts[i], entrySafeZone, reachable);

                var room = new RoomInstance
                {
                    GridPosition = pos,
                    IsStartRoom = cell.Type == FloorCellType.Start,
                    IsLastRoom = i == order.Count - 1,
                    Preset = preset,
                    Tiles = tiles
                };

                rooms[pos] = room;

                // A sala inicial fica de fora: um baú a dois passos do nascimento não é
                // um achado. A última também: lá já tem o chefe e a saída.
                if (!online && i > 0 && i < order.Count - 1)
                {
                    // Mesma validação do spawn de inimigo: chão de verdade, alcançável a
                    // pé a partir das portas, e fora da zona de respiro da entrada.
                    List<Vector2Int> cells = RoomDecorator.PlaceableCells(tiles, reachable, entrySafeZone);
                    if (cells.Count > 0)
                    {
                        chestOptions.Add((room, cells));
                    }
                }
            }

            PlaceChest(chestOptions);

            Rooms = rooms;
            return true;
        }

        /// <summary>
        /// Um baú por andar, no máximo, e nem sempre. Sorteado entre TODAS as salas
        /// elegíveis depois de montar o andar inteiro — decidir sala a sala favoreceria as
        /// primeiras, que são as sorteadas primeiro.
        /// </summary>
        private void PlaceChest(List<(RoomInstance room, List<Vector2Int> cells)> options)
        {
            if (options.Count == 0 || Random.value > chestChance)
            {
                return;
            }

            var (room, cells) = options[Random.Range(0, options.Count)];
            room.ChestCell = cells[Random.Range(0, cells.Count)];
        }

        private RoomPreset PickPreset(FloorCellType type)
        {
            if (type == FloorCellType.Start && startRoomPreset != null)
            {
                return startRoomPreset;
            }

            if (normalRoomPresets == null || normalRoomPresets.Length == 0)
            {
                return startRoomPreset;
            }

            return normalRoomPresets[Random.Range(0, normalRoomPresets.Length)];
        }

        /// <summary>Abre as portas conectadas e devolve as direções em que elas ficaram.</summary>
        private static List<Vector2Int> CarveDoors(int[] tiles, Vector2Int pos, FloorCell cell)
        {
            var directions = new List<Vector2Int>();

            foreach (Vector2Int neighbor in cell.Connections)
            {
                Vector2Int direction = neighbor - pos;
                Vector2Int doorCell = RoomDoorLayout.GetCell(direction);
                tiles[doorCell.y * RoomPreset.Width + doorCell.x] = (int)RoomTile.Door;
                directions.Add(direction);
            }

            return directions;
        }

        /// <summary>
        /// Última etapa da montagem de uma sala. Inimigos não são desenhados no preset nem
        /// pelo RoomDecorator: aqui o script escolhe, entre as células que sobraram como
        /// chão de verdade, onde os "targetCount" inimigos vão nascer. Uma célula só entra
        /// no sorteio se for chão (nunca parede nem buraco), estiver fora da zona segura da
        /// porta de entrada e alcançar TODAS as portas da sala a pé (<paramref name="reachable"/>).
        /// </summary>
        private static void ApplyEnemyCount(int[] tiles, int targetCount, RectInt? entrySafeZone, bool[] reachable)
        {
            // Qualquer célula Enemy que viesse do preset volta a ser chão: quem decide onde
            // eles nascem é este método, não o desenho da sala.
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == (int)RoomTile.Enemy)
                {
                    tiles[i] = (int)RoomTile.Floor;
                }
            }

            List<Vector2Int> spots = RoomDecorator.PlaceableCells(tiles, reachable, entrySafeZone);
            Shuffle(spots);

            int spawnCount = Mathf.Min(targetCount, spots.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                tiles[spots[i].y * RoomPreset.Width + spots[i].x] = (int)RoomTile.Enemy;
            }
        }

        private static void Shuffle(List<Vector2Int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
