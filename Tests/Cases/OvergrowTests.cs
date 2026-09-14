using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using ProceduralHappy.Room;

public static class OvergrowTests
{
    const int W = RoomPreset.Width, H = RoomPreset.Height;
    static int Idx(int x, int y) => y * W + x;

    public static bool Run()
    {
        // desliga paredes soltas e buracos: sobra só o overgrow pra medir
        var s = new RoomDecorationSettings();
        foreach (var f in new[] { "minWallClusters", "maxWallClusters", "minPits", "maxPits" })
            typeof(RoomDecorationSettings).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, 0);

        var noDoors = new List<Vector2Int>();
        var hist = new int[4];
        int samples = 0;

        for (int run = 0; run < 3000; run++)
        {
            UnityEngine.Random.Reseed(100000 + run);
            int[] tiles = Empty();
            int[] before = (int[])tiles.Clone();
            RoomDecorator.Decorate(tiles, noDoors, false, s);

            // pula as colunas perto dos cantos: ali a borda lateral tambem cresce pra dentro
            for (int x = 5; x < W - 5; x++)
            {
                int grown = 0;
                for (int y = 1; y <= 3 && tiles[Idx(x, y)] == (int)RoomTile.Wall && before[Idx(x, y)] != (int)RoomTile.Wall; y++) grown++;
                hist[grown]++; samples++;
            }
        }

        // Probabilidade encadeada 75% -> 45% -> 25%, ou seja:
        //   0 blocos = 25%            (falhou o 1o sorteio)
        //   1 bloco  = 75 - 75*45     = 41,25%
        //   2 blocos = 75*45 - ...*25 = 25,31%
        //   3 blocos = 75*45*25       =  8,44%
        double[] expected = { 25.0, 41.25, 25.31, 8.44 };
        bool ok = true;

        Console.WriteLine("--- overgrow isolado (borda de baixo, 3000 salas) ---");
        for (int g = 0; g <= 3; g++)
        {
            double measured = 100.0 * hist[g] / samples;
            double drift = Math.Abs(measured - expected[g]);

            Console.WriteLine($"  {g} bloco(s): medido {measured,5:F2}%   esperado {expected[g],5:F2}%   desvio {drift,4:F2}");

            // 1 ponto percentual em ~90 mil amostras: folga larga para o ruído do
            // sorteio e apertada o bastante para pegar uma chance trocada.
            if (drift > 1.0)
            {
                Console.WriteLine("    fora da tolerância");
                ok = false;
            }
        }

        Console.WriteLine(ok ? "OVERGROW: OK" : "OVERGROW: FALHOU");
        return ok;
    }

    static int[] Empty()
    {
        var t = new int[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            t[Idx(x, y)] = (x == 0 || y == 0 || x == W - 1 || y == H - 1) ? (int)RoomTile.Wall : (int)RoomTile.Floor;
        return t;
    }
}
