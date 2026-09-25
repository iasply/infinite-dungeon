using System;
using ProceduralHappy.Level;

/// <summary>
/// A curva de inimigos por sala. Vale um teste porque a regra é fácil de descrever e
/// fácil de errar por um: "a segunda sala tem 3" e "cada sala tem uma a mais" precisam
/// valer ao mesmo tempo, e um índice trocado satisfaz uma e quebra a outra.
///
/// Também é o que segura a regressão do problema antigo: a quantidade era sorteada com
/// teto de Fibonacci, então a mesma sala podia vir com 1 ou com 13 inimigos.
/// </summary>
public static class EnemyScalingTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== inimigos por sala ===");

        // O FloorGenerator gera de 3 a 8 salas; vale conferir a faixa inteira.
        for (int rooms = 3; rooms <= 8; rooms++)
        {
            int[] counts = EnemyScaling.BuildRoomEnemyCounts(rooms);
            int total = 0;
            foreach (int c in counts) total += c;

            Console.WriteLine($"  andar de {rooms} salas: [{string.Join(", ", counts)}]   total {total}");

            if (counts[0] != 0)
            {
                Console.WriteLine("    a sala inicial tem inimigo"); ok = false;
            }

            if (counts[rooms - 1] != 1)
            {
                Console.WriteLine("    a sala do chefe não tem exatamente 1"); ok = false;
            }

            // a segunda sala é a primeira com luta, e começa em 3
            if (rooms >= 3 && counts[1] != 3)
            {
                Console.WriteLine($"    a segunda sala tem {counts[1]}, esperado 3"); ok = false;
            }

            // +1 por sala entre as do meio
            for (int i = 2; i < rooms - 1; i++)
            {
                if (counts[i] != counts[i - 1] + 1)
                {
                    Console.WriteLine($"    sala {i + 1}: {counts[i]} não é {counts[i - 1]} + 1"); ok = false;
                }
            }
        }

        // Determinístico: duas chamadas têm que dar o mesmo andar. Era isto que o sorteio
        // com teto de Fibonacci não garantia.
        int[] a = EnemyScaling.BuildRoomEnemyCounts(8);
        for (int attempt = 0; attempt < 20; attempt++)
        {
            int[] b = EnemyScaling.BuildRoomEnemyCounts(8);
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    Console.WriteLine("  a curva mudou entre duas chamadas: ainda sorteia"); ok = false;
                    attempt = 20;
                    break;
                }
            }
        }

        // casos degenerados não podem estourar
        if (EnemyScaling.BuildRoomEnemyCounts(0).Length != 0) { Console.WriteLine("  0 salas"); ok = false; }
        if (EnemyScaling.BuildRoomEnemyCounts(1)[0] != 0) { Console.WriteLine("  1 sala: a inicial ganhou inimigo"); ok = false; }

        int[] two = EnemyScaling.BuildRoomEnemyCounts(2);
        if (two[0] != 0 || two[1] != 1) { Console.WriteLine("  2 salas: início e chefe"); ok = false; }

        Console.WriteLine(ok ? "CURVA DE INIMIGOS: OK" : "CURVA DE INIMIGOS: FALHOU");
        return ok;
    }
}
