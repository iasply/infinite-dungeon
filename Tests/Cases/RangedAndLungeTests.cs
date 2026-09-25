using System;
using ProceduralHappy.Enemy;
using ProceduralHappy.Weapons;

/// <summary>
/// Duas regras que mudaram juntas: o arqueiro inimigo passou a enxergar e atirar de bem
/// mais longe (6 blocos antes, ~13 agora), e toda flecha do jogo ficou 20% mais rápida.
///
/// A primeira só é segura por causa da segunda, e é essa amarração que este teste protege:
/// a flecha morre por TEMPO DE VIDA, então o alcance real dela é velocidade × duração. Se
/// alguém puxar a velocidade do arco para baixo um dia, o arqueiro pesado volta a atirar de
/// uma distância que a flecha dele não cobre — ficaria parado longe, disparando no ar, e o
/// jogo não acusaria nada. Aqui acusa.
/// </summary>
public static class RangedAndLungeTests
{
    /// <summary>O alcance de detecção antigo. É o piso que a mudança tinha que superar.</summary>
    private const float OldDetectionTiles = 6f;

    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== arco: velocidade e alcance real da flecha ===");

        // +20% em cima da base antiga (10), igual para as três variações.
        ok &= Same("arco equilibrado", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Balanced).ProjectileSpeed, 12f);
        ok &= Same("arco leve", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Swift).ProjectileSpeed, 12f * 1.35f);
        ok &= Same("arco pesado", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy).ProjectileSpeed, 12f * 0.75f);

        Console.WriteLine($"{"variação",-20} {"vel (jog)",10} {"vel (inim)",11} {"voo (blocos)",13}");

        foreach (WeaponVariant v in Enum.GetValues(typeof(WeaponVariant)))
        {
            WeaponDefinition mine = WeaponCatalog.Get(WeaponKind.Bow, v);
            WeaponDefinition theirs = EnemyArsenal.ForEnemy(mine);

            float reach = theirs.ProjectileSpeed * theirs.ProjectileLifetime;

            Console.WriteLine($"{mine.DisplayName,-20} {mine.ProjectileSpeed,10:F1} " +
                              $"{theirs.ProjectileSpeed,11:F1} {reach,13:F1}");

            // A flecha do inimigo tem que cobrir MAIS que o alcance antigo — senão afastá-lo
            // o transforma num inimigo inofensivo em vez de num inimigo mais perigoso.
            if (reach <= OldDetectionTiles)
            {
                Console.WriteLine($"    a flecha de {mine.DisplayName} só voa {reach:F1} blocos: " +
                                  "ele atiraria de uma distância que ela não alcança");
                ok = false;
            }
        }

        Console.WriteLine("=== impulsos da arrancada, por arma ===");

        foreach (WeaponKind k in Enum.GetValues(typeof(WeaponKind)))
        {
            WeaponDefinition w = WeaponCatalog.Get(k, WeaponVariant.Balanced);
            int bursts = EnemyArsenal.LungeBursts(w);
            int expected = k == WeaponKind.Hammer ? 2 : 1;

            Console.WriteLine($"  {k,-8} {bursts} impulso(s)");

            if (bursts != expected)
            {
                Console.WriteLine($"    {k}: esperado {expected}"); ok = false;
            }
        }

        // A conta não pode depender da variação: leve, equilibrado e pesado do martelo
        // arrancam igual. O eixo das variações é ritmo, não comportamento.
        foreach (WeaponVariant v in Enum.GetValues(typeof(WeaponVariant)))
        {
            if (EnemyArsenal.LungeBursts(WeaponCatalog.Get(WeaponKind.Hammer, v)) != 2)
            {
                Console.WriteLine($"  martelo {v} não deu dois impulsos"); ok = false;
            }
        }

        Console.WriteLine(ok ? "ARCO/ARRANCADA: OK" : "ARCO/ARRANCADA: FALHOU");
        return ok;
    }

    static bool Same(string what, float actual, float expected)
    {
        if (Math.Abs(actual - expected) < 0.0001f) return true;
        Console.WriteLine($"  {what}: {actual} != {expected}");
        return false;
    }
}
