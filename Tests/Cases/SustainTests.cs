using System;
using UnityEngine;
using ProceduralHappy.Weapons;

public static class SustainTests
{
    // Numeros do jogador na cena: Stamina max 100, regen 15/s.
    const float StaminaMax = 100f;
    const float Regen = 15f;

    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== quantos golpes emendados, e quanto rende sustentado ===");
        Console.WriteLine($"{"arma",-24} {"seguidos",9} {"dps pico",9} {"dps sust",9}");

        foreach (WeaponKind k in Enum.GetValues(typeof(WeaponKind)))
        {
            var w = WeaponCatalog.Get(k, WeaponVariant.Balanced);

            // quantos cabem na barra cheia antes de a estamina acabar
            int burst = (int)Math.Floor(StaminaMax / w.StaminaCost);

            // pico: limitado so pela cadencia
            double peak = w.Damage / w.Cooldown;

            // sustentado: com a barra vazia, so da pra atacar no ritmo da regeneracao
            double sustained = w.Damage * (Regen / w.StaminaCost);

            Console.WriteLine($"{w.DisplayName,-24} {burst,9} {peak,9:F1} {sustained,9:F1}");
        }

        var sword = WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced);
        var hammer = WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Balanced);
        var bow = WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Balanced);

        int swordBurst = (int)Math.Floor(StaminaMax / sword.StaminaCost);
        Console.WriteLine($"  espada emenda {swordBurst} golpes (antes do ajuste: {(int)Math.Floor(StaminaMax / 15f)})");
        if (swordBurst >= 6) { Console.WriteLine("    continua emendando tanto quanto antes"); ok = false; }

        double swordSust = sword.Damage * (Regen / sword.StaminaCost);
        double hammerSust = hammer.Damage * (Regen / hammer.StaminaCost);
        double bowSust = bow.Damage * (Regen / bow.StaminaCost);

        // o ajuste so faz sentido se a espada deixar de ganhar tambem no longo prazo:
        // ela e a arma de rajada, nao a de aguentar a luta inteira
        if (swordSust > hammerSust || swordSust > bowSust)
        { Console.WriteLine("    a espada ainda rende mais que as outras no sustentado"); ok = false; }

        Console.WriteLine(ok ? "SUSTENTACAO: OK" : "SUSTENTACAO: FALHOU");
        return ok;
    }
}
