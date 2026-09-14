using System;
using UnityEngine;
using ProceduralHappy.Weapons;

public static class WeaponCatalogTests
{
    public static bool Run()
    {
        Console.WriteLine("=== catalogo (jogador) ===");
        Console.WriteLine($"{"arma",-26} {"cadencia",9} {"dano",6} {"stam",6} {"dps",6} {"stam/s",7}");

        bool ok = true;
        var seen = new System.Collections.Generic.HashSet<string>();

        foreach (WeaponKind k in Enum.GetValues(typeof(WeaponKind)))
        {
            foreach (WeaponVariant v in Enum.GetValues(typeof(WeaponVariant)))
            {
                var w = WeaponCatalog.Get(k, v);
                if (!seen.Add(w.DisplayName)) { Console.WriteLine($"  NOME DUPLICADO: {w.DisplayName}"); ok = false; }
                if (w.Kind != k || w.Variant != v) { Console.WriteLine($"  INDICE ERRADO em {k}/{v}"); ok = false; }

                Console.WriteLine($"{w.DisplayName,-26} {w.Cooldown,9:F2} {w.Damage,6:F1} {w.StaminaCost,6:F1} " +
                                  $"{w.Damage / w.Cooldown,6:F1} {w.StaminaCost / w.Cooldown,7:F1}");
            }
            Console.WriteLine();
        }

        // o equilibrado tem que ser exatamente o balanceamento antigo do jogador
        ok &= Same("Projectile/cooldown", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Balanced).Cooldown, 1.2f);
        ok &= Same("Projectile/dano", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Balanced).Damage, 15f);
        ok &= Same("Projectile/stam", WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Balanced).StaminaCost, 20f);
        ok &= Same("AreaSlash/cooldown", WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Balanced).Cooldown, 1.5f);
        ok &= Same("AreaSlash/dano", WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Balanced).Damage, 25f);
        ok &= Same("Espada/cooldown", WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced).Cooldown, 0.345f);
        ok &= Same("Espada/dano", WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced).Damage, 10f);
        ok &= Same("Espada/estamina", WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced).StaminaCost, 18.75f);

        // monotonia do eixo rapida -> pesada
        foreach (WeaponKind k in Enum.GetValues(typeof(WeaponKind)))
        {
            var s = WeaponCatalog.Get(k, WeaponVariant.Swift);
            var b = WeaponCatalog.Get(k, WeaponVariant.Balanced);
            var h = WeaponCatalog.Get(k, WeaponVariant.Heavy);

            if (!(s.Cooldown < b.Cooldown && b.Cooldown < h.Cooldown)) { Console.WriteLine($"  {k}: cadencia nao monotonica"); ok = false; }
            if (!(s.Damage < b.Damage && b.Damage < h.Damage)) { Console.WriteLine($"  {k}: dano nao monotonico"); ok = false; }
            if (!(s.StaminaCost < b.StaminaCost && b.StaminaCost < h.StaminaCost)) { Console.WriteLine($"  {k}: estamina nao monotonica"); ok = false; }
            if (k == WeaponKind.Bow && !(s.ProjectileSpeed > b.ProjectileSpeed && b.ProjectileSpeed > h.ProjectileSpeed))
            { Console.WriteLine("  Projectile: velocidade do tiro nao monotonica"); ok = false; }

            // alcance/largura sao da FORMA: nao podem variar entre variacoes
            if (s.ReachTiles != b.ReachTiles || b.ReachTiles != h.ReachTiles) { Console.WriteLine($"  {k}: alcance variou"); ok = false; }
            if (s.WidthTiles != b.WidthTiles || b.WidthTiles != h.WidthTiles) { Console.WriteLine($"  {k}: largura variou"); ok = false; }

            // DPS parecido entre variacoes: o eixo e ritmo, nao poder bruto
            float dpsS = s.Damage / s.Cooldown, dpsB = b.Damage / b.Cooldown, dpsH = h.Damage / h.Cooldown;
            float spread = Math.Max(dpsS, Math.Max(dpsB, dpsH)) / Math.Min(dpsS, Math.Min(dpsB, dpsH));
            if (spread > 1.15f) { Console.WriteLine($"  {k}: DPS varia {spread:F2}x entre variacoes (>1.15)"); ok = false; }
        }

        Console.WriteLine("=== escala do inimigo (equilibrado) vs numeros antigos ===");
        Report("Arco", WeaponKind.Bow, 1.8f, 10f, 20f);
        Report("Martelo", WeaponKind.Hammer, 2.0f, 14f, 30f);
        Report("Espada", WeaponKind.Sword, 0.6f, 6f, 12f);

        Console.WriteLine(ok ? "ARMAS: OK" : "ARMAS: FALHOU");
        return ok;
    }

    static void Report(string label, WeaponKind kind, float oldCd, float oldDmg, float oldStam)
    {
        var w = ProceduralHappy.Enemy.EnemyArsenal.ForEnemy(WeaponCatalog.Get(kind, WeaponVariant.Balanced));
        Console.WriteLine($"{label,-12} cadencia {w.Cooldown,5:F2} (antes {oldCd,4:F2})   " +
                          $"dano {w.Damage,5:F1} (antes {oldDmg,4:F0})   estamina {w.StaminaCost,5:F1} (antes {oldStam,4:F0})");
    }

    static bool Same(string what, float actual, float expected)
    {
        if (Math.Abs(actual - expected) < 0.0001f) return true;
        Console.WriteLine($"  {what}: {actual} != {expected}");
        return false;
    }
}

public static class NameAndReachTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== nomes e alcance ===");

        var expectedNames = new (WeaponKind k, WeaponVariant v, string name)[]
        {
            (WeaponKind.Bow,    WeaponVariant.Swift,    "Arco leve"),
            (WeaponKind.Bow,    WeaponVariant.Balanced, "Arco equilibrado"),
            (WeaponKind.Bow,    WeaponVariant.Heavy,    "Arco pesado"),
            (WeaponKind.Hammer, WeaponVariant.Swift,    "Martelo leve"),
            (WeaponKind.Hammer, WeaponVariant.Balanced, "Martelo equilibrado"),
            (WeaponKind.Hammer, WeaponVariant.Heavy,    "Martelo pesado"),
            (WeaponKind.Sword,  WeaponVariant.Swift,    "Espada leve"),
            (WeaponKind.Sword,  WeaponVariant.Balanced, "Espada equilibrada"),
            (WeaponKind.Sword,  WeaponVariant.Heavy,    "Espada pesada"),
        };

        foreach (var (k, v, name) in expectedNames)
        {
            string got = WeaponCatalog.Get(k, v).DisplayName;
            string mark = got == name ? "ok" : "ERRADO";
            Console.WriteLine($"  {got,-22} {mark}");
            if (got != name) { Console.WriteLine($"    esperado \"{name}\""); ok = false; }
        }

        float sword = WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced).ReachTiles;
        Console.WriteLine($"  alcance da espada: {sword:0} blocos (era 2)");
        if (sword != 3f) { Console.WriteLine("    esperado 3"); ok = false; }

        // o alcance de engajamento tem que acompanhar, senao o inimigo para longe de mais
        float engage = WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced).EngageRangeTiles;
        if (engage < sword) { Console.WriteLine($"    engaja a {engage} mas alcanca {sword}: ataca sem acertar"); ok = false; }

        Console.WriteLine(ok ? "NOMES/ALCANCE: OK" : "NOMES/ALCANCE: FALHOU");
        return ok;
    }
}
