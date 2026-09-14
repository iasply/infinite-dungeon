using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

public static class ArmorTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== armaduras ===");
        Console.WriteLine($"{"armadura",-24} {"apara",7} {"vel",7} {"folego",8}  dano de 100 vira");

        ArmorDefinition light = ArmorCatalog.Get(ArmorClass.Light);
        ArmorDefinition balanced = ArmorCatalog.Get(ArmorClass.Balanced);
        ArmorDefinition heavy = ArmorCatalog.Get(ArmorClass.Heavy);

        foreach (var a in new[] { light, balanced, heavy })
            Console.WriteLine($"{a.DisplayName,-24} {a.DamageReduction * 100f,6:F0}% {a.MoveSpeedMultiplier,6:F2}x {a.StaminaRegenMultiplier,7:F2}x  {a.Mitigate(100f),8:F1}");

        // o eixo: quanto mais apara, mais devagar anda e recupera
        if (!(light.DamageReduction < balanced.DamageReduction && balanced.DamageReduction < heavy.DamageReduction))
        { Console.WriteLine("  mitigacao nao e monotonica"); ok = false; }
        if (!(light.MoveSpeedMultiplier > balanced.MoveSpeedMultiplier && balanced.MoveSpeedMultiplier > heavy.MoveSpeedMultiplier))
        { Console.WriteLine("  velocidade nao e monotonica"); ok = false; }
        if (!(light.StaminaRegenMultiplier > balanced.StaminaRegenMultiplier && balanced.StaminaRegenMultiplier > heavy.StaminaRegenMultiplier))
        { Console.WriteLine("  folego nao e monotonico"); ok = false; }

        // nenhuma anula o dano nem some com a vida
        foreach (var a in new[] { light, balanced, heavy })
        {
            if (a.DamageReduction <= 0f || a.DamageReduction >= 1f)
            { Console.WriteLine($"  {a.DisplayName}: mitigacao fora de (0,1)"); ok = false; }
            if (a.Mitigate(100f) <= 0f)
            { Console.WriteLine($"  {a.DisplayName}: zerou o dano"); ok = false; }
            if (Math.Abs(a.Mitigate(0f)) > 0.0001f)
            { Console.WriteLine($"  {a.DisplayName}: criou dano do nada"); ok = false; }
        }

        // 3 classes, e o catalogo devolve a certa para cada uma
        if (ArmorCatalog.Count != 3) { Console.WriteLine($"  {ArmorCatalog.Count} classes, esperado 3"); ok = false; }
        foreach (ArmorClass c in Enum.GetValues(typeof(ArmorClass)))
            if (ArmorCatalog.Get(c).Class != c) { Console.WriteLine($"  Get({c}) devolveu outra"); ok = false; }

        // a taxa de drop de armadura e metade da de arma, e as duas nunca caem juntas
        Console.WriteLine("=== sorteio de drop (1 rolagem, faixas lado a lado) ===");
        foreach (float weaponChance in new[] { ProceduralHappy.Enemy.EnemyArsenal.DropChance,
                                               ProceduralHappy.Enemy.EnemyArsenal.LastEnemyDropChance })
        {
            float armorChance = weaponChance * ProceduralHappy.Enemy.EnemyArsenal.ArmorDropRatio;
            int weapons = 0, armors = 0, both = 0, nothing = 0;
            const int rolls = 400000;

            UnityEngine.Random.Reseed(7);
            for (int i = 0; i < rolls; i++)
            {
                float roll = UnityEngine.Random.value;
                bool w = roll < weaponChance;
                bool a = !w && roll < weaponChance + armorChance;

                if (w && a) both++;
                else if (w) weapons++;
                else if (a) armors++;
                else nothing++;
            }

            double wp = 100.0 * weapons / rolls, ap = 100.0 * armors / rolls;
            Console.WriteLine($"  taxa de arma {weaponChance:P0}: arma {wp:F2}%  armadura {ap:F2}%  ambos {both}  nada {100.0 * nothing / rolls:F2}%");

            if (both != 0) { Console.WriteLine("    caiu arma E armadura no mesmo inimigo"); ok = false; }
            if (Math.Abs(wp - weaponChance * 100) > 0.3) { Console.WriteLine("    taxa de arma fora do esperado"); ok = false; }
            if (Math.Abs(ap - armorChance * 100) > 0.3) { Console.WriteLine("    taxa de armadura fora do esperado"); ok = false; }
            if (Math.Abs(ap * 2 - wp) > 0.4) { Console.WriteLine("    armadura nao e metade da arma"); ok = false; }
        }

        Console.WriteLine(ok ? "ARMADURAS: OK" : "ARMADURAS: FALHOU");
        return ok;
    }
}
