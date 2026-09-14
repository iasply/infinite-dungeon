using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Room;

public static class PathfindingTests
{
    const int W = RoomPreset.Width, H = RoomPreset.Height;
    static int Idx(int x, int y) => y * W + x;
    static int Idx(Vector2Int c) => c.y * W + c.x;

    public static bool Run()
    {
        var settings = new RoomDecorationSettings();
        var allDirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        int runs = 1500;
        int costMismatch = 0, gradientStuck = 0, cornerCuts = 0, unreachableMismatch = 0;
        int enemyMissesADoor = 0, enemiesChecked = 0;
        long totalSteps = 0; int paths = 0;

        for (int run = 0; run < runs; run++)
        {
            UnityEngine.Random.Reseed(500000 + run);

            var doors = new List<Vector2Int>();
            int doorCount = UnityEngine.Random.Range(1, 5);
            var pool = new List<Vector2Int>(allDirs);
            for (int i = 0; i < doorCount; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                doors.Add(pool[k]); pool.RemoveAt(k);
            }

            int[] tiles = MakeRoom(doors);
            RoomDecorator.Decorate(tiles, doors, false, settings);

            bool[] walkable = new bool[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = (RoomTile)tiles[i];
                walkable[i] = t == RoomTile.Floor || t == RoomTile.Door || t == RoomTile.Enemy;
            }

            // ---- regra: inimigo só nasce onde alcança TODAS as portas
            bool[] spawnable = RoomDecorator.ComputeReachableFromAllDoors(tiles, doors);
            var perDoor = new List<bool[]>();
            foreach (var d in doors) perDoor.Add(RoomDecorator.ComputeReachable(tiles, RoomDoorLayout.GetCell(d)));

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != (int)RoomTile.Floor || !spawnable[i]) continue;
                enemiesChecked++;
                foreach (var r in perDoor) if (!r[i]) { enemyMissesADoor++; break; }
            }

            // ---- Dijkstra: origem numa célula andável aleatória (o jogador)
            var map = new DijkstraMap(W, H);
            map.SetWalkable(walkable);

            Vector2Int source = RandomWalkable(walkable);
            map.Recalculate(source);

            int[] reference = ReferenceDijkstra(walkable, source);

            for (int i = 0; i < tiles.Length; i++)
            {
                var cell = new Vector2Int(i % W, i / W);
                int mine = map.GetCost(cell);
                int theirs = reference[i];

                if (mine != theirs) costMismatch++;
                if ((mine == DijkstraMap.Unreachable) != (theirs == int.MaxValue)) unreachableMismatch++;
            }

            // ---- descer a ladeira sempre chega na origem, sem cortar quina
            for (int i = 0; i < tiles.Length; i++)
            {
                if (!walkable[i] || reference[i] == int.MaxValue) continue;

                var cur = new Vector2Int(i % W, i / W);
                int guard = 0;

                while (cur != source)
                {
                    if (++guard > W * H) { gradientStuck++; break; }
                    if (!map.TryGetBestNeighbour(cur, out Vector2Int next)) { gradientStuck++; break; }

                    int dx = next.x - cur.x, dy = next.y - cur.y;
                    if (dx != 0 && dy != 0 &&
                        (!walkable[Idx(next.x, cur.y)] || !walkable[Idx(cur.x, next.y)])) cornerCuts++;

                    cur = next;
                    totalSteps++;
                }

                if (cur == source) paths++;
            }
        }

        Console.WriteLine("=== Dijkstra ===");
        Console.WriteLine($"salas testadas............... {runs}");
        Console.WriteLine($"custo != referencia.......... {costMismatch}");
        Console.WriteLine($"inalcancavel divergente...... {unreachableMismatch}");
        Console.WriteLine($"gradiente travou............. {gradientStuck}");
        Console.WriteLine($"cortou quina na diagonal..... {cornerCuts}");
        Console.WriteLine($"caminhos que chegaram........ {paths}  (passos medios {totalSteps / (double)Math.Max(1, paths):F1})");
        Console.WriteLine("=== spawn: alcanca todas as portas ===");
        Console.WriteLine($"celulas liberadas p/ spawn... {enemiesChecked}");
        Console.WriteLine($"...que perdem alguma porta... {enemyMissesADoor}");

        return costMismatch == 0 && unreachableMismatch == 0 && gradientStuck == 0
               && cornerCuts == 0 && enemyMissesADoor == 0 && paths > 0;
    }

    // Dijkstra de referencia, escrito do zero com uma lista simples (O(n^2)) pra nao
    // compartilhar nada com a implementacao sob teste.
    static int[] ReferenceDijkstra(bool[] walkable, Vector2Int source)
    {
        int n = W * H;
        var dist = new int[n];
        var done = new bool[n];
        for (int i = 0; i < n; i++) dist[i] = int.MaxValue;

        var extra = new int[n];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            extra[Idx(x, y)] = Touches(walkable, x, y) ? DijkstraMap.NearObstaclePenalty : 0;

        if (!walkable[Idx(source)]) return dist;
        dist[Idx(source)] = 0;

        var steps = new (int dx, int dy, int cost)[]
        {
            (0,1,DijkstraMap.OrthogonalCost), (0,-1,DijkstraMap.OrthogonalCost),
            (-1,0,DijkstraMap.OrthogonalCost), (1,0,DijkstraMap.OrthogonalCost),
            (-1,1,DijkstraMap.DiagonalCost), (1,1,DijkstraMap.DiagonalCost),
            (-1,-1,DijkstraMap.DiagonalCost), (1,-1,DijkstraMap.DiagonalCost),
        };

        while (true)
        {
            int best = -1, bestDist = int.MaxValue;
            for (int i = 0; i < n; i++)
                if (!done[i] && dist[i] < bestDist) { best = i; bestDist = dist[i]; }
            if (best < 0) break;
            done[best] = true;

            int cx = best % W, cy = best / W;
            foreach (var (dx, dy, cost) in steps)
            {
                int nx = cx + dx, ny = cy + dy;
                if (nx < 0 || nx >= W || ny < 0 || ny >= H) continue;
                if (!walkable[Idx(nx, ny)]) continue;
                if (dx != 0 && dy != 0 && (!walkable[Idx(nx, cy)] || !walkable[Idx(cx, ny)])) continue;

                int cand = bestDist + cost + extra[Idx(nx, ny)];
                if (cand < dist[Idx(nx, ny)]) dist[Idx(nx, ny)] = cand;
            }
        }

        return dist;
    }

    static bool Touches(bool[] walkable, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            int nx = x + dx, ny = y + dy;
            if (nx < 0 || nx >= W || ny < 0 || ny >= H || !walkable[Idx(nx, ny)]) return true;
        }
        return false;
    }

    static Vector2Int RandomWalkable(bool[] walkable)
    {
        for (int i = 0; i < 500; i++)
        {
            var c = new Vector2Int(UnityEngine.Random.Range(1, W - 1), UnityEngine.Random.Range(1, H - 1));
            if (walkable[Idx(c)]) return c;
        }
        return new Vector2Int(W / 2, H / 2);
    }

    static int[] MakeRoom(List<Vector2Int> doors)
    {
        var t = new int[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            t[Idx(x, y)] = (x == 0 || y == 0 || x == W - 1 || y == H - 1) ? (int)RoomTile.Wall : (int)RoomTile.Floor;
        foreach (var d in doors) { var c = RoomDoorLayout.GetCell(d); t[Idx(c)] = (int)RoomTile.Door; }
        return t;
    }
}
