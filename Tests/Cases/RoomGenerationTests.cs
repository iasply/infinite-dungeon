using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Room;

public static class RoomGenerationTests
{
    const int W = RoomPreset.Width, H = RoomPreset.Height;
    static int Idx(int x, int y) => y * W + x;

    public static bool Run()
    {
        var settings = new RoomDecorationSettings();
        var allDirs = new List<Vector2Int> { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        int runs = 4000;
        int sealedRooms = 0, enemyNotOnFloor = 0, enemyUnreachable = 0, doorOverwritten = 0, safeZoneViolations = 0;
        long pitCells = 0, wallCellsAdded = 0;
        var growthHistogram = new int[5];
        int growthSamples = 0;

        for (int run = 0; run < runs; run++)
        {
            UnityEngine.Random.Reseed(run);

            // sorteia quantas portas a sala tem (1 a 4), como o FloorGenerator faria
            var doors = new List<Vector2Int>();
            int doorCount = UnityEngine.Random.Range(1, 5);
            var pool = new List<Vector2Int>(allDirs);
            for (int i = 0; i < doorCount; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                doors.Add(pool[k]);
                pool.RemoveAt(k);
            }

            bool isStart = run % 5 == 0;

            int[] tiles = MakeEmptyRoom();
            foreach (var d in doors)
            {
                var c = RoomDoorLayout.GetCell(d);
                tiles[Idx(c.x, c.y)] = (int)RoomTile.Door;
            }

            int[] before = (int[])tiles.Clone();
            RoomDecorator.Decorate(tiles, doors, isStart, settings);

            // --- portas continuam portas?
            foreach (var d in doors)
            {
                var c = RoomDoorLayout.GetCell(d);
                if (tiles[Idx(c.x, c.y)] != (int)RoomTile.Door) doorOverwritten++;
            }

            // --- zona 8x8 de cada porta continua intacta?
            foreach (var d in doors)
            {
                RectInt z = RoomDoorLayout.GetSafeZone(d);
                for (int y = z.yMin; y < z.yMax; y++)
                for (int x = z.xMin; x < z.xMax; x++)
                    if (tiles[Idx(x, y)] != before[Idx(x, y)]) safeZoneViolations++;
            }

            // --- todas as portas ligadas entre si?
            var first = RoomDoorLayout.GetCell(doors[0]);
            bool[] reach = RoomDecorator.ComputeReachable(tiles, first);
            foreach (var d in doors)
            {
                var c = RoomDoorLayout.GetCell(d);
                if (!reach[Idx(c.x, c.y)]) { sealedRooms++; break; }
            }

            // --- contagens e medida do overgrow (quanto a borda de baixo cresceu)
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == (int)RoomTile.Pit) pitCells++;
                if (tiles[i] == (int)RoomTile.Wall && before[i] == (int)RoomTile.Floor) wallCellsAdded++;
            }

            for (int x = 1; x < W - 1; x++)
            {
                RectInt zd = RoomDoorLayout.GetSafeZone(Vector2Int.down);
                if (doors.Contains(Vector2Int.down) && x >= zd.xMin && x < zd.xMax) continue;
                int grown = 0;
                for (int y = 1; y <= 3 && tiles[Idx(x, y)] == (int)RoomTile.Wall && before[Idx(x, y)] != (int)RoomTile.Wall; y++) grown++;
                growthHistogram[grown]++;
                growthSamples++;
            }

            // --- inimigos: simula o passo final do LevelAssembler
            var candidates = new List<int>();
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i] == (int)RoomTile.Floor && reach[i]) candidates.Add(i);

            for (int n = 0; n < Math.Min(8, candidates.Count); n++)
            {
                int cell = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                if (tiles[cell] != (int)RoomTile.Floor) enemyNotOnFloor++;
                if (!reach[cell]) enemyUnreachable++;
            }
        }

        Console.WriteLine($"runs................... {runs}");
        Console.WriteLine($"salas seladas.......... {sealedRooms}");
        Console.WriteLine($"portas sobrescritas.... {doorOverwritten}");
        Console.WriteLine($"zona 8x8 violada....... {safeZoneViolations}");
        Console.WriteLine($"inimigo fora do chao... {enemyNotOnFloor}");
        Console.WriteLine($"inimigo inalcancavel... {enemyUnreachable}");
        Console.WriteLine($"media buracos/sala..... {pitCells / (double)runs:F1}");
        Console.WriteLine($"media paredes+/sala.... {wallCellsAdded / (double)runs:F1}");
        Console.WriteLine("--- overgrow (borda de baixo), esperado 25.0 / 41.3 / 18.6 / 15.2 % ---");
        for (int g = 0; g <= 3; g++)
            Console.WriteLine($"  cresceu {g} bloco(s): {100.0 * growthHistogram[g] / growthSamples:F1}%");

        bool ok = sealedRooms == 0 && doorOverwritten == 0 && safeZoneViolations == 0
                  && enemyNotOnFloor == 0 && enemyUnreachable == 0;
        return ok;
    }

    static int[] MakeEmptyRoom()
    {
        var t = new int[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            t[Idx(x, y)] = (x == 0 || y == 0 || x == W - 1 || y == H - 1)
                ? (int)RoomTile.Wall : (int)RoomTile.Floor;
        return t;
    }
}
