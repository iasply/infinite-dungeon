using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Room;

/// <summary>
/// Onde o baú (e o inimigo) pode nascer. As duas validações que o pedido exige — chão de
/// verdade, e alcançável a pé a partir das portas — vivem numa função só,
/// <see cref="RoomDecorator.PlaceableCells"/>, e é ela que este teste aperta.
///
/// A parte alcançável é a que não dá pra conferir a olho: o decorador espalha paredes e
/// buracos e isso cria bolsões de chão legítimo que ninguém pisa. Um baú lá dentro seria
/// visível e impossível.
/// </summary>
public static class ChestPlacementTests
{
    const int W = RoomPreset.Width, H = RoomPreset.Height;
    static int Idx(Vector2Int c) => c.y * W + c.x;

    public static bool Run()
    {
        var settings = new RoomDecorationSettings();
        var allDirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        int runs = 2000;
        int notFloor = 0, unreachableFromSomeDoor = 0, insideSafeZone = 0, roomsWithNoSpot = 0;
        long totalSpots = 0;

        for (int run = 0; run < runs; run++)
        {
            UnityEngine.Random.Reseed(900000 + run);

            var doors = new List<Vector2Int>();
            int doorCount = UnityEngine.Random.Range(1, 5);
            var pool = new List<Vector2Int>(allDirs);
            for (int i = 0; i < doorCount; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                doors.Add(pool[k]);
                pool.RemoveAt(k);
            }

            int[] tiles = MakeRoom(doors);
            RoomDecorator.Decorate(tiles, doors, false, settings);

            bool[] reachable = RoomDecorator.ComputeReachableFromAllDoors(tiles, doors);
            RectInt safeZone = RoomDoorLayout.GetSafeZone(doors[0]);

            List<Vector2Int> spots = RoomDecorator.PlaceableCells(tiles, reachable, safeZone);
            totalSpots += spots.Count;

            if (spots.Count == 0)
            {
                roomsWithNoSpot++;
                continue;
            }

            // Cada porta confere por conta própria: "alcançável" tem que valer a partir de
            // TODAS elas, não só da que a interseção usou primeiro.
            var perDoor = new List<bool[]>();
            foreach (Vector2Int d in doors)
            {
                perDoor.Add(RoomDecorator.ComputeReachable(tiles, RoomDoorLayout.GetCell(d)));
            }

            foreach (Vector2Int spot in spots)
            {
                if (tiles[Idx(spot)] != (int)RoomTile.Floor) notFloor++;
                if (safeZone.Contains(spot)) insideSafeZone++;

                foreach (bool[] fromDoor in perDoor)
                {
                    if (!fromDoor[Idx(spot)]) { unreachableFromSomeDoor++; break; }
                }
            }
        }

        Console.WriteLine("=== onde o baú pode nascer ===");
        Console.WriteLine($"salas testadas.............. {runs}");
        Console.WriteLine($"média de lugares válidos.... {totalSpots / (double)runs:F0}");
        Console.WriteLine($"salas sem nenhum lugar...... {roomsWithNoSpot}");
        Console.WriteLine($"lugar que não era chão...... {notFloor}");
        Console.WriteLine($"lugar sem caminho p/ porta.. {unreachableFromSomeDoor}");
        Console.WriteLine($"lugar dentro da zona segura. {insideSafeZone}");

        bool ok = notFloor == 0 && unreachableFromSomeDoor == 0 && insideSafeZone == 0;

        // Uma sala sem nenhum lugar válido não é erro (o andar simplesmente não ganha baú
        // ali), mas se fosse comum o baú quase nunca apareceria.
        if (roomsWithNoSpot > runs / 100)
        {
            Console.WriteLine("  salas sem lugar demais: o baú quase nunca apareceria");
            ok = false;
        }

        Console.WriteLine(ok ? "BAÚ: OK" : "BAÚ: FALHOU");
        return ok;
    }

    static int[] MakeRoom(List<Vector2Int> doors)
    {
        var t = new int[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            t[y * W + x] = (x == 0 || y == 0 || x == W - 1 || y == H - 1)
                ? (int)RoomTile.Wall : (int)RoomTile.Floor;

        foreach (Vector2Int d in doors)
        {
            t[Idx(RoomDoorLayout.GetCell(d))] = (int)RoomTile.Door;
        }

        return t;
    }
}
