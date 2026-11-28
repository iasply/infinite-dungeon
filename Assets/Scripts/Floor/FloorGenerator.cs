using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Floor
{
    /// <summary>
    /// Gera a topologia macro de uma fase (grid gridSize x gridSize): quantas salas
    /// existem, onde ficam e como se conectam. Não sabe nada sobre o conteúdo de cada
    /// sala (paredes, portas, inimigos) — isso é montado depois pelo LevelAssembler,
    /// a partir de presets do domínio Room.
    /// </summary>
    public class FloorGenerator : MonoBehaviour
    {
        [SerializeField] private int gridSize = 9;
        [SerializeField] private int minRooms = 3;
        [SerializeField] private int maxRooms = 8;
        [SerializeField] private int maxAttempts = 200;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        public Dictionary<Vector2Int, FloorCell> Cells { get; private set; }
        public List<Vector2Int> CellOrder { get; private set; }
        public Vector2Int StartPosition { get; private set; }
        public int GridSize => gridSize;

        public bool Generate()
        {
            int targetRoomCount = Random.Range(minRooms, maxRooms + 1);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (TryGenerate(targetRoomCount, out var cells, out var order))
                {
                    Cells = cells;
                    CellOrder = order;
                    StartPosition = order[0];
                    return true;
                }
            }

            Debug.LogError($"Falha ao gerar a fase com {targetRoomCount} salas após {maxAttempts} tentativas.");
            return false;
        }

        /// <summary>
        /// Andar fixo e reto, sem sorteio: <paramref name="count"/> salas lado a lado no meio
        /// do grid, cada uma ligada à vizinha. É o formato do PvP online (lobby, arena,
        /// lobby), onde a topologia não pode variar nem depender de sorte.
        /// </summary>
        public bool GenerateLinear(int count)
        {
            count = Mathf.Clamp(count, 2, gridSize);

            var cells = new Dictionary<Vector2Int, FloorCell>();
            var order = new List<Vector2Int>();

            int y = gridSize / 2;
            int firstX = (gridSize - count) / 2;

            for (int i = 0; i < count; i++)
            {
                var position = new Vector2Int(firstX + i, y);
                cells.Add(position, new FloorCell
                {
                    Position = position,
                    Type = i == 0 ? FloorCellType.Start : FloorCellType.Normal,
                });

                if (i > 0)
                {
                    Vector2Int previous = order[i - 1];
                    cells[previous].Connections.Add(position);
                    cells[position].Connections.Add(previous);
                }

                order.Add(position);
            }

            Cells = cells;
            CellOrder = order;
            StartPosition = order[0];
            return true;
        }

        private bool TryGenerate(int targetRoomCount, out Dictionary<Vector2Int, FloorCell> cells, out List<Vector2Int> order)
        {
            cells = new Dictionary<Vector2Int, FloorCell>();
            order = new List<Vector2Int>();

            Vector2Int start = GetRandomBorderCell();
            cells.Add(start, new FloorCell { Position = start, Type = FloorCellType.Start });
            order.Add(start);

            Vector2Int current = start;

            while (cells.Count < targetRoomCount)
            {
                var candidates = GetValidNeighbors(current, cells);
                if (candidates.Count == 0)
                {
                    // Beco sem saída: reinicia a tentativa de geração inteira.
                    return false;
                }

                Vector2Int next = candidates[Random.Range(0, candidates.Count)];

                cells[current].Connections.Add(next);

                var nextCell = new FloorCell { Position = next, Type = FloorCellType.Normal };
                nextCell.Connections.Add(current);
                cells.Add(next, nextCell);
                order.Add(next);

                current = next;
            }

            return true;
        }

        private Vector2Int GetRandomBorderCell()
        {
            int edge = Random.Range(0, 4);
            int coord = Random.Range(0, gridSize);

            return edge switch
            {
                0 => new Vector2Int(coord, 0),
                1 => new Vector2Int(coord, gridSize - 1),
                2 => new Vector2Int(0, coord),
                _ => new Vector2Int(gridSize - 1, coord),
            };
        }

        private List<Vector2Int> GetValidNeighbors(Vector2Int from, Dictionary<Vector2Int, FloorCell> cells)
        {
            var result = new List<Vector2Int>();

            foreach (var dir in Directions)
            {
                Vector2Int candidate = from + dir;
                if (IsInsideGrid(candidate) && !cells.ContainsKey(candidate))
                {
                    result.Add(candidate);
                }
            }

            return result;
        }

        private bool IsInsideGrid(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < gridSize && pos.y >= 0 && pos.y < gridSize;
        }
    }
}
