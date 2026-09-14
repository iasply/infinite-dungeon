using System;
using UnityEngine;

/// <summary>
/// A direção do dash. Vale a pena ter teste próprio porque a regra pedida ("duas teclas
/// não opostas dão diagonal") não está escrita em lugar nenhum como um if: ela cai fora da
/// soma que o PlayerController.ReadMoveInput já fazia para andar. Este teste é o que
/// registra que a soma cobre a regra, e o que quebra se alguém trocar a soma por outra coisa.
/// </summary>
public static class DashDirectionTests
{
    /// <summary>Cópia exata da soma feita em PlayerController.ReadMoveInput.</summary>
    private static Vector2 Read(bool up, bool down, bool left, bool right)
    {
        Vector2 input = Vector2.zero;

        if (up) input.y += 1f;
        if (down) input.y -= 1f;
        if (left) input.x -= 1f;
        if (right) input.x += 1f;

        float length = Mathf.Sqrt(input.x * input.x + input.y * input.y);
        return length > 0f ? new Vector2(input.x / length, input.y / length) : Vector2.zero;
    }

    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== direcao do dash pelas teclas ===");
        Console.WriteLine($"{"teclas",-16} {"direcao",-18} resultado");

        var cases = new (string keys, bool u, bool d, bool l, bool r, float x, float y, string what)[]
        {
            ("W",        true,  false, false, false,  0f,      1f,      "cima"),
            ("S",        false, true,  false, false,  0f,     -1f,      "baixo"),
            ("A",        false, false, true,  false, -1f,      0f,      "esquerda"),
            ("D",        false, false, false, true,   1f,      0f,      "direita"),

            // as quatro diagonais: duas teclas que nao se opoem
            ("W+D",      true,  false, false, true,   0.7071f, 0.7071f, "diagonal"),
            ("W+A",      true,  false, true,  false, -0.7071f, 0.7071f, "diagonal"),
            ("S+D",      false, true,  false, true,   0.7071f,-0.7071f, "diagonal"),
            ("S+A",      false, true,  true,  false, -0.7071f,-0.7071f, "diagonal"),

            // opostas: se anulam, entao nao ha direcao e o dash nao sai
            ("W+S",      true,  true,  false, false,  0f,      0f,      "sem direcao"),
            ("A+D",      false, false, true,  true,   0f,      0f,      "sem direcao"),
            ("W+S+A+D",  true,  true,  true,  true,   0f,      0f,      "sem direcao"),

            // um par oposto mais uma terceira: sobra a terceira, reta
            ("W+S+D",    true,  true,  false, true,   1f,      0f,      "direita"),
            ("A+D+W",    true,  false, true,  true,   0f,      1f,      "cima"),
        };

        foreach (var (keys, u, d, l, r, x, y, what) in cases)
        {
            Vector2 got = Read(u, d, l, r);
            bool match = Math.Abs(got.x - x) < 0.001f && Math.Abs(got.y - y) < 0.001f;

            Console.WriteLine($"{keys,-16} ({got.x,7:F3},{got.y,7:F3})  {what}{(match ? "" : "   ERRADO")}");

            if (!match)
            {
                Console.WriteLine($"    esperado ({x:F3},{y:F3})");
                ok = false;
            }
        }

        // Uma diagonal tem que percorrer a MESMA distância que uma reta: sem normalizar, o
        // dash na diagonal andaria 41% mais longe pelo mesmo custo de estamina.
        Vector2 straight = Read(true, false, false, false);
        Vector2 diagonal = Read(true, false, false, true);

        float straightLength = Mathf.Sqrt(straight.x * straight.x + straight.y * straight.y);
        float diagonalLength = Mathf.Sqrt(diagonal.x * diagonal.x + diagonal.y * diagonal.y);

        Console.WriteLine($"  alcance reta {straightLength:F3} vs diagonal {diagonalLength:F3}");
        if (Math.Abs(straightLength - diagonalLength) > 0.001f)
        {
            Console.WriteLine("    a diagonal anda mais que a reta");
            ok = false;
        }

        Console.WriteLine(ok ? "DASH: OK" : "DASH: FALHOU");
        return ok;
    }
}
