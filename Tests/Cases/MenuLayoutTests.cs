using System;
using System.Collections.Generic;

public static class MenuLayoutTests
{
    // Os mesmos numeros do MainMenu. Se um mudar la e nao aqui, o teste para de valer —
    // por isso ele imprime as faixas, para a conferencia ser visual tambem.
    const float TitleY = 200f, ResultY = 128f, DetailY = 88f, FirstButtonY = 14f;
    const float ButtonH = 56f, ButtonGap = 16f;
    const float TitleH = 80f, ResultH = 40f, DetailH = 28f;

    // metade da altura util: 1080 / MenuScale(1.4) / 2
    const float HalfScreen = 1080f / 1.4f / 2f;

    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== layout do menu (pior caso: derrota, com as duas linhas) ===");

        float step = ButtonH + ButtonGap;
        var blocks = new List<(string name, float y, float h)>
        {
            ("titulo",       TitleY,                 TitleH),
            ("'Voce morreu'",ResultY,                ResultH),
            ("o que perdeu", DetailY,                DetailH),
            ("[Jogar]",      FirstButtonY,           ButtonH),
            ("[Meu arsenal]",FirstButtonY - step,    ButtonH),
            ("[Sair]",       FirstButtonY - step * 2,ButtonH),
        };

        for (int i = 0; i < blocks.Count; i++)
        {
            var (name, y, h) = blocks[i];
            float top = y + h / 2f, bottom = y - h / 2f;
            string gap = i + 1 < blocks.Count
                ? $"folga {bottom - (blocks[i + 1].y + blocks[i + 1].h / 2f),5:F0}"
                : "";
            Console.WriteLine($"  {name,-15} {bottom,7:F0} .. {top,6:F0}   {gap}");

            if (top > HalfScreen || bottom < -HalfScreen)
            { Console.WriteLine("    sai da tela"); ok = false; }

            if (i + 1 < blocks.Count)
            {
                var (nextName, ny, nh) = blocks[i + 1];
                float overlap = (ny + nh / 2f) - bottom;
                if (overlap > 0f)
                { Console.WriteLine($"    SOBREPOE {nextName} em {overlap:F0}"); ok = false; }
            }
        }

        Console.WriteLine($"  tela util: -{HalfScreen:F0} .. {HalfScreen:F0}");
        Console.WriteLine(ok ? "LAYOUT DO MENU: OK" : "LAYOUT DO MENU: FALHOU");
        return ok;
    }
}
