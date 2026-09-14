using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Weapons;

public static class VaultTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== arsenal ===");

        WeaponVault.Clear();
        if (WeaponVault.Count != 0) { Console.WriteLine("  nao comeca vazio"); ok = false; }
        if (WeaponVault.Owned().Count != 0) { Console.WriteLine("  Owned nao comeca vazio"); ok = false; }

        // uma vitoria carregando 3 armas
        var run1 = new List<WeaponDefinition>
        {
            WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy),
            WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Swift),
            WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Balanced),
        };

        var added = WeaponVault.Store(run1);
        Console.WriteLine($"  1a vitoria: guardou {added.Count} ineditas, acervo {WeaponVault.Count}/{WeaponCatalog.Count}");
        if (added.Count != 3 || WeaponVault.Count != 3) { Console.WriteLine("    esperado 3 e 3"); ok = false; }

        foreach (var w in run1)
            if (!WeaponVault.Contains(w)) { Console.WriteLine($"    {w.DisplayName} nao entrou"); ok = false; }

        // uma vitoria repetindo duas e trazendo uma nova
        var run2 = new List<WeaponDefinition>
        {
            WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy),      // repetida
            WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Swift),   // repetida
            WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Heavy),    // inedita
        };

        added = WeaponVault.Store(run2);
        Console.WriteLine($"  2a vitoria: guardou {added.Count} inedita(s) ({string.Join(", ", added.ConvertAll(w => w.DisplayName))}), acervo {WeaponVault.Count}");
        if (added.Count != 1 || WeaponVault.Count != 4) { Console.WriteLine("    esperado 1 e 4"); ok = false; }

        // o acervo nao pode inventar arma que nao foi guardada
        foreach (var w in WeaponVault.Owned())
            if (!WeaponVault.Contains(w)) { Console.WriteLine("    Owned devolveu algo que nao esta guardado"); ok = false; }
        if (WeaponVault.Owned().Count != WeaponVault.Count) { Console.WriteLine("    Owned e Count divergem"); ok = false; }

        // colecionar tudo
        var all = new List<WeaponDefinition>();
        for (int i = 0; i < WeaponCatalog.Count; i++) all.Add(WeaponCatalog.GetAt(i));
        WeaponVault.Store(all);
        Console.WriteLine($"  depois de colecionar tudo: {WeaponVault.Count}/{WeaponCatalog.Count}");
        if (WeaponVault.Count != WeaponCatalog.Count) { Console.WriteLine("    nao colecionou tudo"); ok = false; }

        // cada arma tem o proprio bit: guardar uma nao pode ligar outra
        WeaponVault.Clear();
        WeaponVault.Store(new List<WeaponDefinition> { WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Balanced) });
        if (WeaponVault.Count != 1) { Console.WriteLine("    guardar uma ligou mais de um bit"); ok = false; }
        if (!WeaponVault.Contains(WeaponKind.Hammer, WeaponVariant.Balanced)) { Console.WriteLine("    bit errado"); ok = false; }

        WeaponVault.Clear();
        if (WeaponVault.Count != 0) { Console.WriteLine("  Clear nao limpou"); ok = false; }

        Console.WriteLine(ok ? "ARSENAL: OK" : "ARSENAL: FALHOU");
        return ok;
    }
}
