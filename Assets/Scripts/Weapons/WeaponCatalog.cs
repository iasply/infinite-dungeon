using System;
using UnityEngine;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// As 9 armas do jogo: 3 formas x 3 variações, construídas uma vez e reaproveitadas.
    ///
    /// Cada forma tem um número BASE (que é o balanceamento equilibrado, o mesmo de antes
    /// desta feature existir) e a variação é um multiplicador em cima dele. A tabela de
    /// multiplicadores está logo abaixo e é o único lugar onde o eixo
    /// "rápida &lt;-&gt; pesada" é definido.
    /// </summary>
    public static class WeaponCatalog
    {
        // Multiplicadores por variação: cadência, dano, estamina, velocidade do projétil.
        // Dano/cadência sobem quase juntos de propósito — o DPS fica parecido entre as
        // três e o que muda de verdade é o ritmo, não o quanto a arma "ganha".
        private static readonly (float cooldown, float damage, float stamina, float projectileSpeed) SwiftScale
            = (0.55f, 0.60f, 0.60f, 1.35f);

        private static readonly (float cooldown, float damage, float stamina, float projectileSpeed) BalancedScale
            = (1f, 1f, 1f, 1f);

        private static readonly (float cooldown, float damage, float stamina, float projectileSpeed) HeavyScale
            = (1.70f, 1.80f, 1.60f, 0.75f);

        private static readonly WeaponDefinition[] All = BuildAll();

        public static int Count => All.Length;

        public static WeaponDefinition Get(WeaponKind kind, WeaponVariant variant) =>
            All[(int)kind * 3 + (int)variant];

        public static WeaponDefinition GetAt(int index) => All[index];

        public static WeaponDefinition Random(WeaponKind kind) =>
            Get(kind, (WeaponVariant)UnityEngine.Random.Range(0, 3));

        public static WeaponDefinition Random() =>
            All[UnityEngine.Random.Range(0, All.Length)];

        private static WeaponDefinition[] BuildAll()
        {
            var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
            var variants = (WeaponVariant[])Enum.GetValues(typeof(WeaponVariant));

            var result = new WeaponDefinition[kinds.Length * variants.Length];

            foreach (WeaponKind kind in kinds)
            {
                foreach (WeaponVariant variant in variants)
                {
                    result[(int)kind * 3 + (int)variant] = Build(kind, variant);
                }
            }

            return result;
        }

        private static WeaponDefinition Build(WeaponKind kind, WeaponVariant variant)
        {
            var scale = variant switch
            {
                WeaponVariant.Swift => SwiftScale,
                WeaponVariant.Heavy => HeavyScale,
                _ => BalancedScale
            };

            // Base = o equilibrado. Alcance, largura e identidade visual são da FORMA e não
            // mudam com a variação: uma arma pesada bate mais forte, não mais longe.
            return kind switch
            {
                WeaponKind.Bow => new WeaponDefinition(
                    kind, variant, Name(kind, variant),
                    cooldown: 1.2f * scale.cooldown,
                    damage: 15f * scale.damage,
                    staminaCost: 20f * scale.stamina,
                    reachTiles: 0f,
                    widthTiles: 0f,
                    engageRangeTiles: 0f, // usa o alcance de detecção
                    // 12 e não 10: +20% em toda flecha do jogo. Como a base é uma só, o
                    // aumento vale igual para as três variações E para o inimigo, que puxa
                    // daqui com o multiplicador dele — o arco fica mais rápido dos dois
                    // lados, sem ninguém ganhar a mudança sozinho.
                    projectileSpeed: 12f * scale.projectileSpeed,
                    projectileLifetime: 2f,
                    tint: Shade(new Color(0.55f, 0.25f, 0.85f), variant)),

                WeaponKind.Hammer => new WeaponDefinition(
                    kind, variant, Name(kind, variant),
                    cooldown: 1.5f * scale.cooldown,
                    damage: 25f * scale.damage,
                    staminaCost: 35f * scale.stamina,
                    reachTiles: 3f,
                    widthTiles: 3f,
                    engageRangeTiles: 2f,
                    projectileSpeed: 0f,
                    projectileLifetime: 0f,
                    tint: Shade(new Color(0.9f, 0.55f, 0.1f), variant),
                    // o martelo atordoa: quanto mais pesado, mais tempo o alvo fica parado
                    stunSeconds: 0.7f * scale.cooldown),

                // A espada estava forte demais: o dano por golpe continua o mesmo, mas cada
                // golpe ficou 25% mais caro em estamina (15 -> 18.75) e a cadência 15% mais
                // lenta (0.30 -> 0.345). As duas coisas atacam a mesma sobra — quantos
                // golpes ela emenda antes de precisar respirar.
                _ => new WeaponDefinition(
                    kind, variant, Name(kind, variant),
                    cooldown: 0.345f * scale.cooldown,
                    damage: 10f * scale.damage,
                    staminaCost: 18.75f * scale.stamina,
                    reachTiles: 3f,        // 3 blocos: estreita, mas alcança tanto quanto o martelo
                    widthTiles: 1f,
                    engageRangeTiles: 3.2f, // acompanha o alcance, senão o inimigo para longe demais pra acertar
                    projectileSpeed: 0f,
                    projectileLifetime: 0f,
                    tint: Shade(new Color(0.15f, 0.75f, 0.85f), variant),
                    // a espada arremessa: quanto mais pesada, mais longe o alvo voa
                    knockbackForce: 6f * scale.damage)
            };
        }

        /// <summary>
        /// Nome do item. O sufixo concorda em gênero com a arma — "Espada pesada", não
        /// "Espada pesado" —, por isso o gênero é parte da identidade de cada forma.
        /// </summary>
        private static string Name(WeaponKind kind, WeaponVariant variant)
        {
            (string noun, bool feminine) = kind switch
            {
                WeaponKind.Bow => ("Arco", false),
                WeaponKind.Hammer => ("Martelo", false),
                _ => ("Espada", true)
            };

            string suffix = variant switch
            {
                WeaponVariant.Swift => "leve", // invariável nos dois gêneros
                WeaponVariant.Heavy => feminine ? "pesada" : "pesado",
                _ => feminine ? "equilibrada" : "equilibrado"
            };

            return $"{noun} {suffix}";
        }

        /// <summary>
        /// Mesma cor da forma, com brilho pela variação: dá pra ler a arma de um inimigo
        /// pela cor (matiz = o que ele faz) e a variação pelo tom (mais claro = mais leve).
        /// </summary>
        private static Color Shade(Color baseColor, WeaponVariant variant)
        {
            float factor = variant switch
            {
                WeaponVariant.Swift => 1.35f,
                WeaponVariant.Heavy => 0.65f,
                _ => 1f
            };

            return new Color(
                Mathf.Clamp01(baseColor.r * factor),
                Mathf.Clamp01(baseColor.g * factor),
                Mathf.Clamp01(baseColor.b * factor),
                baseColor.a);
        }
    }
}
