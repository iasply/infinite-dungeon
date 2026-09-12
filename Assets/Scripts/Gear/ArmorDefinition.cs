using UnityEngine;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// Uma armadura concreta. Imutável, igual à WeaponDefinition — e, como ela, a MESMA
    /// definição serve jogador e inimigo: uma pesada é pesada dos dois lados.
    ///
    /// Nenhum campo mexe em vida máxima de propósito: armadura aqui é mitigação e
    /// mobilidade, não um segundo medidor de vida.
    /// </summary>
    public sealed class ArmorDefinition
    {
        public ArmorClass Class { get; }
        public string DisplayName { get; }

        /// <summary>Fração do dano que a armadura apara. 0.25 = entra 75% do golpe.</summary>
        public float DamageReduction { get; }

        /// <summary>Multiplicador da velocidade de quem veste.</summary>
        public float MoveSpeedMultiplier { get; }

        /// <summary>Multiplicador da regeneração de estamina de quem veste.</summary>
        public float StaminaRegenMultiplier { get; }

        public Color Tint { get; }

        public ArmorDefinition(ArmorClass armorClass, string displayName, float damageReduction,
            float moveSpeedMultiplier, float staminaRegenMultiplier, Color tint)
        {
            Class = armorClass;
            DisplayName = displayName;
            DamageReduction = damageReduction;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            StaminaRegenMultiplier = staminaRegenMultiplier;
            Tint = tint;
        }

        /// <summary>O que sobra de um golpe depois de passar por esta armadura.</summary>
        public float Mitigate(float damage) => damage * (1f - DamageReduction);

        public override string ToString() => DisplayName;
    }
}
