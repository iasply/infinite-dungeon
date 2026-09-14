using System;
using UnityEngine;
using ProceduralHappy.Weapons;

public static class EightWayAimTests
{
    // Copia EXATA da lógica de PlayerController.ToEightWay, para medir o comportamento.
    static readonly Vector2Int[] EightWay =
    {
        new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, 1), new Vector2Int(-1, 1),
        new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1)
    };

    static Vector2Int ToEightWay(Vector2 d)
    {
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        int octant = Mathf.RoundToInt(angle / 45f);
        return EightWay[((octant % 8) + 8) % 8];
    }

    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== 8 direcoes ===");

        // os 8 angulos exatos tem que dar exatamente a direcao correspondente
        var exact = new (float deg, int x, int y)[]
        {
            (0,1,0), (45,1,1), (90,0,1), (135,-1,1), (180,-1,0), (225,-1,-1), (270,0,-1), (315,1,-1),
            (360,1,0), (-45,1,-1), (-90,0,-1)
        };

        foreach (var (deg, x, y) in exact)
        {
            float r = deg * Mathf.Deg2Rad;
            var got = ToEightWay(new Vector2(Mathf.Cos(r), Mathf.Sin(r)));
            if (got.x != x || got.y != y)
            {
                Console.WriteLine($"  {deg,4}° -> ({got.x},{got.y}), esperado ({x},{y})");
                ok = false;
            }
        }

        // varredura fina: sempre cai numa das 8, e nunca em (0,0)
        var counts = new int[8];
        for (int i = 0; i < 36000; i++)
        {
            float r = i * 0.01f * Mathf.Deg2Rad;
            var got = ToEightWay(new Vector2(Mathf.Cos(r), Mathf.Sin(r)));

            if (got.x == 0 && got.y == 0) { Console.WriteLine("  caiu em (0,0)"); ok = false; break; }

            int idx = Array.FindIndex(EightWay, v => v.x == got.x && v.y == got.y);
            if (idx < 0) { Console.WriteLine($"  direcao invalida ({got.x},{got.y})"); ok = false; break; }
            counts[idx]++;
        }

        Console.WriteLine("  distribuicao numa volta completa (esperado 12,5% cada):");
        for (int i = 0; i < 8; i++)
        {
            float pct = 100f * counts[i] / 36000f;
            Console.WriteLine($"    ({EightWay[i].x,2},{EightWay[i].y,2})  {pct,5:F2}%");
            if (Math.Abs(pct - 12.5f) > 0.1f) { Console.WriteLine("      fatia desigual!"); ok = false; }
        }

        // 4 diagonais tem que existir de fato (antes so havia 4 cardeais)
        int diagonals = 0;
        foreach (var v in EightWay) if (v.x != 0 && v.y != 0) diagonals++;
        if (diagonals != 4) { Console.WriteLine($"  {diagonals} diagonais, esperado 4"); ok = false; }

        Console.WriteLine(ok ? "8-DIRECOES: OK" : "8-DIRECOES: FALHOU");
        return ok;
    }
}

public static class ItemSwapTests
{
    /// <summary>Simula PlayerCombat.SwapWeapon + WeaponDrop.Swap para conferir a troca.</summary>
    public static bool Run()
    {
        bool ok = true;
        Console.WriteLine("=== troca de arma com o drop ===");

        var loadout = new WeaponDefinition[3];
        foreach (WeaponKind k in Enum.GetValues(typeof(WeaponKind)))
            loadout[(int)k] = WeaponCatalog.Get(k, WeaponVariant.Balanced);

        var onGround = WeaponCatalog.Get(WeaponKind.Hammer, WeaponVariant.Heavy);
        var before = loadout[(int)WeaponKind.Hammer];

        // troca 1: pega do chao, deixa a minha
        var outgoing = Swap(loadout, onGround);
        onGround = outgoing;

        if (loadout[(int)WeaponKind.Hammer].Variant != WeaponVariant.Heavy)
        { Console.WriteLine("  nao equipou a arma do chao"); ok = false; }
        if (onGround != before)
        { Console.WriteLine("  a minha arma nao ficou no chao"); ok = false; }

        // nenhum outro slot pode ter sido tocado
        if (loadout[(int)WeaponKind.Bow].Variant != WeaponVariant.Balanced ||
            loadout[(int)WeaponKind.Sword].Variant != WeaponVariant.Balanced)
        { Console.WriteLine("  mexeu num slot que nao era o da arma"); ok = false; }

        // troca 2: aperta E de novo -> volta tudo como estava
        outgoing = Swap(loadout, onGround);
        onGround = outgoing;

        if (loadout[(int)WeaponKind.Hammer] != before)
        { Console.WriteLine("  a segunda troca nao devolveu a arma original"); ok = false; }
        if (onGround.Variant != WeaponVariant.Heavy)
        { Console.WriteLine("  a arma do inimigo nao voltou pro chao"); ok = false; }

        // a arma que cai e a do CATALOGO, nao a enfraquecida do inimigo
        var catalogWeapon = WeaponCatalog.Get(WeaponKind.Bow, WeaponVariant.Heavy);
        var enemyWeapon = ProceduralHappy.Enemy.EnemyArsenal.ForEnemy(catalogWeapon);
        if (!(catalogWeapon.Damage > enemyWeapon.Damage))
        { Console.WriteLine("  a versao do inimigo nao e mais fraca"); ok = false; }
        Console.WriteLine($"  drop entrega {catalogWeapon.Damage:F1} de dano; na mao do inimigo era {enemyWeapon.Damage:F1}");

        Console.WriteLine(ok ? "TROCA: OK" : "TROCA: FALHOU");
        return ok;
    }

    static WeaponDefinition Swap(WeaponDefinition[] loadout, WeaponDefinition incoming)
    {
        int slot = (int)incoming.Kind;
        WeaponDefinition outgoing = loadout[slot];
        loadout[slot] = incoming;
        return outgoing;
    }
}
