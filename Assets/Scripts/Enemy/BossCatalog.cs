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
        // Números revisados pra cima: os chefes viravam anticlímax rápido demais depois de
        // um andar inteiro de aquecimento. Vida e dano subiram em todos, e a barra de
        // adrenalina enche mais rápido — a habilidade especial (o golpe que ensina a arma
        // dele ao jogador) aparece bem mais vezes na luta, em vez de ser um evento raro.
        private static readonly BossDefinition[] All =
        {
            new BossDefinition(
                WeaponKind.Bow, "A Caçadora",
                healthMultiplier: 5f,
                damageMultiplier: 1.3f,
                scale: 1.25f,
                adrenalineMultiplier: 2.6f,
                retreatTiles: 6f,
                tint: new Color(0.62f, 0.35f, 0.95f)),

            new BossDefinition(
                WeaponKind.Hammer, "O Colosso",
                healthMultiplier: 9f,
                damageMultiplier: 1.5f,
                scale: 1.6f,
                adrenalineMultiplier: 2.2f,
                retreatTiles: 0f,
                tint: new Color(1f, 0.5f, 0.12f)),

            new BossDefinition(
                WeaponKind.Sword, "O Duelista",
                healthMultiplier: 6.5f,
                damageMultiplier: 1.35f,
                scale: 1.3f,
                adrenalineMultiplier: 3f,
                retreatTiles: 0f,
                tint: new Color(0.2f, 0.9f, 1f))
        };

        public static int Count => All.Length;

        public static BossDefinition GetAt(int index) => All[index];

        public static BossDefinition For(WeaponKind kind) => All[(int)kind];

        public static BossDefinition Random() => All[UnityEngine.Random.Range(0, All.Length)];
    }
}
