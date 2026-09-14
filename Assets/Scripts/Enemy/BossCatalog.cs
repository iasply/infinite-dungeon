using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Os três chefes, um por arma. Cada um é a resposta à pergunta "e se alguém levasse
    /// esta arma ao limite?", e por isso cada um cobra uma coisa diferente do jogador:
    ///
    ///   Caçadora (arco)   — RECUA. Nunca deixa você chegar, e enche a sala de flechas.
    ///                       Cobra o dash e o uso de parede e buraco como cobertura.
    ///   Colosso (martelo) — AVANÇA. Devagar, enorme, e a investida atravessa a sala.
    ///                       Cobra ler a preparação e não estar na frente quando ela sai.
    ///   Duelista (espada) — GRUDA. Rápido, e o rodopio pune ficar perto.
    ///                       Cobra atacar em janelas curtas e sair.
    ///
    /// Os três usam as MESMAS armas e habilidades do jogador. É isso que faz a luta ser
    /// legível: você já sentiu o rodopio na sua mão antes de levar um.
    /// </summary>
    public static class BossCatalog
    {
        private static readonly BossDefinition[] All =
        {
            new BossDefinition(
                WeaponKind.Bow, "A Caçadora",
                healthMultiplier: 4f,
                damageMultiplier: 1.1f,
                scale: 1.25f,
                adrenalineMultiplier: 2.2f,
                retreatTiles: 5f,
                tint: new Color(0.62f, 0.35f, 0.95f)),

            new BossDefinition(
                WeaponKind.Hammer, "O Colosso",
                healthMultiplier: 7f,
                damageMultiplier: 1.3f,
                scale: 1.6f,
                adrenalineMultiplier: 1.8f,
                retreatTiles: 0f,
                tint: new Color(1f, 0.5f, 0.12f)),

            new BossDefinition(
                WeaponKind.Sword, "O Duelista",
                healthMultiplier: 5f,
                damageMultiplier: 1.15f,
                scale: 1.3f,
                adrenalineMultiplier: 2.6f,
                retreatTiles: 0f,
                tint: new Color(0.2f, 0.9f, 1f))
        };

        public static int Count => All.Length;

        public static BossDefinition GetAt(int index) => All[index];

        public static BossDefinition For(WeaponKind kind) => All[(int)kind];

        public static BossDefinition Random() => All[UnityEngine.Random.Range(0, All.Length)];
    }
}
