using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Floor;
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

        public Dictionary<Vector2Int, RoomInstance> Rooms { get; private set; }
        public FloorGenerator FloorGenerator => floorGenerator;

        public bool Assemble()
        {
            if (floorGenerator.Cells == null && !floorGenerator.Generate())
            {
                return false;
            }

            var rooms = new Dictionary<Vector2Int, RoomInstance>();
            List<Vector2Int> order = floorGenerator.CellOrder;
            int[] enemyCounts = EnemyScaling.BuildRoomEnemyCounts(order.Count);

            for (int i = 0; i < order.Count; i++)
            {
                Vector2Int pos = order[i];
                FloorCell cell = floorGenerator.Cells[pos];

                RoomPreset preset = PickPreset(cell.Type);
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
                RoomDecorator.Decorate(tiles, doorDirections, cell.Type == FloorCellType.Start, decoration);

                RectInt? entrySafeZone = null;
                if (i > 0)
                {
                    entrySafeZone = RoomDoorLayout.GetSafeZone(order[i - 1] - pos);
                }

                ApplyEnemyCount(tiles, enemyCounts[i], entrySafeZone,
                    RoomDecorator.ComputeReachableFromAllDoors(tiles, doorDirections));

                rooms[pos] = new RoomInstance
                {
                    GridPosition = pos,
                    IsStartRoom = cell.Type == FloorCellType.Start,
                    IsLastRoom = i == order.Count - 1,
                    Preset = preset,
                    Tiles = tiles
                };
            }

            Rooms = rooms;
            return true;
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
            var floorIndices = new List<int>();
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == (int)RoomTile.Enemy)
                {
                    tiles[i] = (int)RoomTile.Floor;
                }

                if (tiles[i] != (int)RoomTile.Floor || !reachable[i])
                {
                    continue;
                }

                int x = i % RoomPreset.Width;
                int y = i / RoomPreset.Width;

                if (entrySafeZone.HasValue && entrySafeZone.Value.Contains(new Vector2Int(x, y)))
                {
                    continue;
                }

                floorIndices.Add(i);
            }

            Shuffle(floorIndices);

            int spawnCount = Mathf.Min(targetCount, floorIndices.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                tiles[floorIndices[i]] = (int)RoomTile.Enemy;
            }
        }

        private static void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
