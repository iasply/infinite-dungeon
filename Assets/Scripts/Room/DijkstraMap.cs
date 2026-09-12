using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Mapa de Dijkstra sobre uma grade: dada uma origem, calcula o custo de TODA célula
    /// até ela de uma vez. Quem persegue não precisa do próprio cálculo — só olha os
    /// vizinhos e desce a ladeira, então N perseguidores custam UM cálculo.
    ///
    /// É um grafo ponderado de verdade, não um BFS disfarçado: a diagonal custa mais que a
    /// ortogonal, e encostar num obstáculo custa mais ainda, o que empurra o caminho pra
    /// longe das quinas. Diagonal só passa se os dois ortogonais do canto estiverem livres.
    ///
    /// Classe pura de propósito: não é MonoBehaviour e não sabe nada de salas nem de
    /// mundo. Quem traduz célula &lt;-&gt; posição é o <see cref="RoomPathfinder"/>.
    /// </summary>
    public sealed class DijkstraMap
    {
        public const int OrthogonalCost = 10;
        public const int DiagonalCost = 14;

        /// <summary>Custo extra de uma célula encostada num obstáculo.</summary>
        public const int NearObstaclePenalty = 6;

        public const int Unreachable = int.MaxValue;

        private static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0),
            new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1)
        };

        private static readonly int[] NeighbourCosts =
        {
            OrthogonalCost, OrthogonalCost, OrthogonalCost, OrthogonalCost,
            DiagonalCost, DiagonalCost, DiagonalCost, DiagonalCost
        };

        private readonly int width;
        private readonly int height;
        private readonly int[] cost;
        private readonly int[] extraCost;
        private readonly MinHeap frontier;

        private bool[] walkable;
        private bool hasField;

        public DijkstraMap(int width, int height)
        {
            this.width = width;
            this.height = height;

            int cells = width * height;
            cost = new int[cells];
            extraCost = new int[cells];
            walkable = new bool[cells];
            frontier = new MinHeap(cells * 2);
        }

        public bool HasField => hasField;

        /// <summary>
        /// Troca a grade de andáveis e recalcula a penalidade de proximidade de obstáculo.
        /// Invalida o campo de custo: é preciso chamar Recalculate de novo.
        /// </summary>
        public void SetWalkable(bool[] cells)
        {
            walkable = cells;
            hasField = false;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    extraCost[Index(x, y)] = TouchesObstacle(x, y) ? NearObstaclePenalty : 0;
                }
            }
        }

        public void Recalculate(Vector2Int source)
        {
            for (int i = 0; i < cost.Length; i++)
            {
                cost[i] = Unreachable;
            }

            hasField = false;

            if (!IsInside(source) || !walkable[Index(source)])
            {
                return;
            }

            frontier.Clear();
            cost[Index(source)] = 0;
            frontier.Push(Index(source), 0);

            while (frontier.Count > 0)
            {
                int index = frontier.Pop(out int poppedCost);
                if (poppedCost > cost[index])
                {
                    continue; // entrada velha: já achamos um caminho melhor pra esta célula
                }

                var cell = new Vector2Int(index % width, index / width);

                for (int i = 0; i < Neighbours.Length; i++)
                {
                    Vector2Int next = cell + Neighbours[i];
                    if (!CanStep(cell, Neighbours[i]))
                    {
                        continue;
                    }

                    int nextIndex = Index(next);
                    int candidate = poppedCost + NeighbourCosts[i] + extraCost[nextIndex];

                    if (candidate < cost[nextIndex])
                    {
                        cost[nextIndex] = candidate;
                        frontier.Push(nextIndex, candidate);
                    }
                }
            }

            hasField = true;
        }

        public int GetCost(Vector2Int cell) => IsInside(cell) ? cost[Index(cell)] : Unreachable;

        public bool IsReachable(Vector2Int cell) => GetCost(cell) != Unreachable;

        /// <summary>
        /// Vizinho de menor custo a partir de <paramref name="from"/> — o próximo passo
        /// rumo à origem. False quando não há caminho, ou quando já se está no fundo do
        /// vale (a própria origem) e não existe vizinho estritamente melhor.
        /// </summary>
        public bool TryGetBestNeighbour(Vector2Int from, out Vector2Int best)
        {
            best = from;

            if (!hasField || !IsInside(from))
            {
                return false;
            }

            int bestCost = cost[Index(from)];
            if (bestCost == Unreachable)
            {
                return false;
            }

            for (int i = 0; i < Neighbours.Length; i++)
            {
                if (!CanStep(from, Neighbours[i]))
                {
                    continue;
                }

                Vector2Int next = from + Neighbours[i];
                int nextCost = cost[Index(next)];

                if (nextCost < bestCost)
                {
                    bestCost = nextCost;
                    best = next;
                }
            }

            return best != from;
        }

        /// <summary>
        /// Diagonal só vale se os dois ortogonais do canto também estiverem livres — sem
        /// isso o caminho "atravessa" a quina de duas paredes encostadas.
        /// </summary>
        private bool CanStep(Vector2Int from, Vector2Int step)
        {
            Vector2Int target = from + step;
            if (!IsInside(target) || !walkable[Index(target)])
            {
                return false;
            }

            if (step.x == 0 || step.y == 0)
            {
                return true;
            }

            return walkable[Index(target.x, from.y)] && walkable[Index(from.x, target.y)];
        }

        private bool TouchesObstacle(int x, int y)
        {
            foreach (Vector2Int offset in Neighbours)
            {
                int nx = x + offset.x;
                int ny = y + offset.y;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height || !walkable[Index(nx, ny)])
                {
                    return true;
                }
            }

            return false;
        }

        private int Index(int x, int y) => y * width + x;

        private int Index(Vector2Int cell) => cell.y * width + cell.x;

        private bool IsInside(Vector2Int cell) =>
            cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;

        /// <summary>
        /// Fila de prioridade mínima. Reaproveitada entre os cálculos: o mapa é refeito
        /// toda vez que a origem muda de célula, e alocar arrays nesse ritmo geraria lixo
        /// pro GC à toa.
        /// </summary>
        private sealed class MinHeap
        {
            private int[] items;
            private int[] priorities;
            private int count;

            public MinHeap(int capacity)
            {
                items = new int[Mathf.Max(1, capacity)];
                priorities = new int[items.Length];
            }

            public int Count => count;

            public void Clear() => count = 0;

            public void Push(int item, int priority)
            {
                if (count == items.Length)
                {
                    System.Array.Resize(ref items, count * 2);
                    System.Array.Resize(ref priorities, count * 2);
                }

                int i = count++;
                items[i] = item;
                priorities[i] = priority;

                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (priorities[parent] <= priorities[i])
                    {
                        break;
                    }

                    Swap(parent, i);
                    i = parent;
                }
            }

            public int Pop(out int priority)
            {
                int item = items[0];
                priority = priorities[0];

                count--;
                if (count > 0)
                {
                    items[0] = items[count];
                    priorities[0] = priorities[count];

                    int i = 0;
                    while (true)
                    {
                        int left = i * 2 + 1;
                        int right = left + 1;
                        int smallest = i;

                        if (left < count && priorities[left] < priorities[smallest]) smallest = left;
                        if (right < count && priorities[right] < priorities[smallest]) smallest = right;
                        if (smallest == i) break;

                        Swap(i, smallest);
                        i = smallest;
                    }
                }

                return item;
            }

            private void Swap(int a, int b)
            {
                (items[a], items[b]) = (items[b], items[a]);
                (priorities[a], priorities[b]) = (priorities[b], priorities[a]);
            }
        }
    }
}
