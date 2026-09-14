using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

public static class KitTests
{
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== kit inicial e set sem sorteio ===");

        WeaponVault.Clear(); WeaponLoadout.Clear(); ArmorVault.Clear();

        // acervo vazio: entrar numa fase tem que dar as 3 equilibradas, nao nada
        var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
        foreach (var k in kinds)
        {
            var w = WeaponLoadout.ForBattle(k);
            if (w == null) { Console.WriteLine($"  {k}: entrou sem arma"); ok = false; }
            else if (w.Variant != WeaponVariant.Balanced) { Console.WriteLine($"  {k}: kit inicial nao e a equilibrada"); ok = false; }
        }
        ArmorVault.EnsureStartingKit();
        Console.WriteLine($"  kit inicial: {WeaponVault.Count} armas, {ArmorVault.Count} armadura(s)");
        if (ArmorVault.Chosen.Class != ArmorCatalog.Starting) { Console.WriteLine("  armadura inicial errada"); ok = false; }

        // a escolha manda, e e estavel (nada de sorteio entre chamadas)
        WeaponVault.Store(new List<WeaponDefinition> { WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Heavy) });
        WeaponLoadout.Choose(WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Heavy));

        var first = WeaponLoadout.ForBattle(WeaponKind.Sword);
        for (int i = 0; i < 50; i++)
            if (WeaponLoadout.ForBattle(WeaponKind.Sword) != first) { Console.WriteLine("  o set mudou entre partidas: ainda sorteia"); ok = false; break; }
        Console.WriteLine($"  escolhido e estavel em 50 leituras: {first.DisplayName}");

        // sem escolha, usa o que tem — e nao a equilibrada se ela nao estiver la
        WeaponVault.Clear(); WeaponLoadout.Clear();
        WeaponVault.Store(new List<WeaponDefinition> { WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy) });
        var bow = WeaponLoadout.ForBattle(WeaponKind.Bow);
        Console.WriteLine($"  so tinha o pesado, levou: {bow.DisplayName}");
        if (bow.Variant != WeaponVariant.Heavy) { Console.WriteLine("    nao levou o que tinha"); ok = false; }

        // armadura: no maximo 3 opcoes, e a escolhida e sempre uma que se tem
        ArmorVault.Clear();
        ArmorVault.Store(ArmorCatalog.Get(ArmorClass.Heavy));
        ArmorVault.Choose(ArmorCatalog.Get(ArmorClass.Heavy));
        if (ArmorVault.Chosen.Class != ArmorClass.Heavy) { Console.WriteLine("  nao escolheu a pesada"); ok = false; }

        ArmorVault.Choose(ArmorCatalog.Get(ArmorClass.Balanced)); // nao tem: nao pode escolher
        if (ArmorVault.Chosen.Class != ArmorClass.Heavy) { Console.WriteLine("  escolheu armadura que nao tem"); ok = false; }
        Console.WriteLine($"  opcoes de armadura: {ArmorVault.Count}/{ArmorCatalog.Count}, vestindo {ArmorVault.Chosen.DisplayName}");
        if (ArmorVault.Count > 3) { Console.WriteLine("  mais de 3 opcoes"); ok = false; }

        // martelo atordoa, espada arremessa, arco nao faz nem um nem outro
        Console.WriteLine("=== efeitos de controle (so na mao do jogador) ===");
        foreach (WeaponVariant v in Enum.GetValues(typeof(WeaponVariant)))
        {
            var hammer = WeaponCatalog.Get(WeaponKind.Hammer, v);
            var sword = WeaponCatalog.Get(WeaponKind.Sword, v);
            var bowW = WeaponCatalog.Get(WeaponKind.Bow, v);

            Console.WriteLine($"  {v,-8} martelo atordoa {hammer.StunSeconds:F2}s   espada arremessa {sword.KnockbackForce:F1}");

            if (hammer.StunSeconds <= 0f) { Console.WriteLine("    martelo nao atordoa"); ok = false; }
            if (hammer.KnockbackForce != 0f) { Console.WriteLine("    martelo arremessa (deveria so atordoar)"); ok = false; }
            if (sword.KnockbackForce <= 0f) { Console.WriteLine("    espada nao arremessa"); ok = false; }
            if (sword.StunSeconds != 0f) { Console.WriteLine("    espada atordoa (deveria so arremessar)"); ok = false; }
            if (bowW.StunSeconds != 0f || bowW.KnockbackForce != 0f) { Console.WriteLine("    arco tem efeito de controle"); ok = false; }

            // nas maos do inimigo, nada disso
            var eh = ProceduralHappy.Enemy.EnemyArsenal.ForEnemy(hammer);
            var es = ProceduralHappy.Enemy.EnemyArsenal.ForEnemy(sword);
            if (eh.StunSeconds != 0f) { Console.WriteLine("    inimigo com martelo atordoa"); ok = false; }
            if (es.KnockbackForce != 0f) { Console.WriteLine("    inimigo com espada arremessa"); ok = false; }
        }

        // mais pesado = atordoa mais / arremessa mais longe
        if (!(WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Swift).StunSeconds
            < WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Heavy).StunSeconds))
        { Console.WriteLine("  atordoamento nao cresce com o peso"); ok = false; }
        if (!(WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Swift).KnockbackForce
            < WeaponCatalog.Get(WeaponKind.Sword, WeaponVariant.Heavy).KnockbackForce))
        { Console.WriteLine("  arremesso nao cresce com o peso"); ok = false; }

        WeaponVault.Clear(); WeaponLoadout.Clear(); ArmorVault.Clear();

        Console.WriteLine(ok ? "KIT/EFEITOS: OK" : "KIT/EFEITOS: FALHOU");
        return ok;
    }
}
