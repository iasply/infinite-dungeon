using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Weapons;

/// <summary>
/// O set que vai para a fase, com atenção ao terceiro estado: "deixei este espaço vazio
/// de propósito". Era exatamente essa distinção que faltava — desmarcar uma arma caía no
/// mesmo valor de "nunca escolhi", o espaço se enchia sozinho com a primeira do acervo, e
/// não havia como entrar numa fase com a mão livre para pegar algo no chão.
/// </summary>
public static class LoadoutTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== set de armas: escolher, esvaziar, perder ===");

        WeaponVault.Clear();
        WeaponLoadout.Clear();

        var bowHeavy = WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy);
        var bowSwift = WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Swift);
        var swordHeavy = WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Heavy);

        // não dá pra levar o que não se tem
        WeaponVault.Clear();
        WeaponLoadout.Choose(bowHeavy);
        WeaponVault.EnsureStartingKit();
        if (WeaponLoadout.IsChosen(bowHeavy))
        {
            Console.WriteLine("  escolheu uma arma fora do acervo"); ok = false;
        }

        WeaponVault.Store(new List<WeaponDefinition> { bowHeavy, bowSwift, swordHeavy });

        // escolher
        WeaponLoadout.Choose(bowHeavy);
        if (!WeaponLoadout.IsChosen(bowHeavy)) { Console.WriteLine("  não escolheu"); ok = false; }
        Console.WriteLine($"  escolhido para Arco: {WeaponLoadout.ForBattle(WeaponKind.Bow)?.DisplayName}");

        // uma de cada tipo: escolher outro arco substitui
        WeaponLoadout.Choose(bowSwift);
        if (WeaponLoadout.IsChosen(bowHeavy)) { Console.WriteLine("  os dois arcos ficaram escolhidos"); ok = false; }
        if (!WeaponLoadout.IsChosen(bowSwift)) { Console.WriteLine("  não substituiu"); ok = false; }
        Console.WriteLine($"  depois de escolher o outro arco: {WeaponLoadout.ForBattle(WeaponKind.Bow)?.DisplayName}");

        // --- o coração desta feature: clicar no que está levando ESVAZIA o espaço
        WeaponLoadout.Choose(bowSwift);

        if (!WeaponLoadout.IsEmpty(WeaponKind.Bow))
        {
            Console.WriteLine("  o espaço não ficou vazio: voltou a se encher sozinho"); ok = false;
        }
        if (WeaponLoadout.ForBattle(WeaponKind.Bow) != null)
        {
            Console.WriteLine("  ForBattle devolveu arma num espaço que devia estar vazio"); ok = false;
        }
        Console.WriteLine($"  depois de clicar no que estava levando: arco {(WeaponLoadout.IsEmpty(WeaponKind.Bow) ? "vazio" : "cheio")}");

        // ...e o espaço vazio não contamina os outros
        if (WeaponLoadout.IsEmpty(WeaponKind.Sword)) { Console.WriteLine("  esvaziar o arco esvaziou a espada"); ok = false; }

        // escolher de novo enche de volta
        WeaponLoadout.Choose(bowHeavy);
        if (WeaponLoadout.IsEmpty(WeaponKind.Bow)) { Console.WriteLine("  não deu pra encher de volta"); ok = false; }

        // --- nunca dá pra ficar sem NENHUMA arma
        WeaponVault.Clear();
        WeaponLoadout.Clear();
        WeaponVault.EnsureStartingKit(); // 3 equilibradas

        var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
        foreach (WeaponKind kind in kinds)
        {
            WeaponDefinition carried = WeaponLoadout.ForBattle(kind);
            WeaponLoadout.Choose(carried); // esvaziar
        }

        int left = WeaponLoadout.CarriedCount();
        Console.WriteLine($"  tentou esvaziar as 3: sobrou {left}");
        if (left < 1) { Console.WriteLine("  entraria na fase desarmado"); ok = false; }

        // --- perder a arma escolhida tira ela do set, sem deixar um set inválido
        WeaponVault.Clear();
        WeaponLoadout.Clear();
        WeaponVault.Store(new List<WeaponDefinition> { swordHeavy, bowHeavy });
        WeaponLoadout.Choose(swordHeavy);

        bool removed = WeaponVault.Remove(swordHeavy);
        Console.WriteLine($"  perdeu a espada levada: {removed}");
        if (!removed) { Console.WriteLine("    devia ter dado pra perder"); ok = false; }

        WeaponDefinition afterLoss = WeaponLoadout.ForBattle(WeaponKind.Sword);
        bool stale = afterLoss != null && afterLoss.Variant == WeaponVariant.Heavy;
        Console.WriteLine(stale ? "  a espada perdida continua no set" : "  a arma perdida saiu do set sozinha");
        if (stale) { ok = false; }

        // --- a última arma nunca é tirada
        Console.WriteLine($"  acervo agora: {WeaponVault.Count}");
        if (WeaponVault.Remove(bowHeavy))
        {
            Console.WriteLine("  tirou a última arma do acervo"); ok = false;
        }
        if (WeaponVault.Count < 1) { Console.WriteLine("  ficou sem arma"); ok = false; }

        WeaponVault.Clear();
        WeaponLoadout.Clear();

        Console.WriteLine(ok ? "SET/PERDA: OK" : "SET/PERDA: FALHOU");
        return ok;
    }
}
