using UnityEngine;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// Uma arma concreta: a combinação de uma <see cref="WeaponKind"/> (a forma do golpe)
    /// com uma <see cref="WeaponVariant"/> (o quão pesada ela é). Imutável — quem precisa
    /// de números diferentes cria outra com <see cref="Scaled"/>, em vez de mexer nesta.
    ///
    /// Player e inimigo leem a MESMA definição: é isso que garante que um golpe rápido é
    /// rápido dos dois lados, e que ajustar uma arma ajusta ela para todo mundo.
    /// </summary>
    public sealed class WeaponDefinition
    {
        public WeaponKind Kind { get; }
        public WeaponVariant Variant { get; }
        public string DisplayName { get; }

        public float Cooldown { get; }
        public float Damage { get; }
        public float StaminaCost { get; }

        /// <summary>Alcance do golpe à frente, em tiles. Ignorado pelo projétil.</summary>
        public float ReachTiles { get; }

        /// <summary>Largura do golpe, em tiles. Ignorada pelo projétil.</summary>
        public float WidthTiles { get; }

        /// <summary>Distância em que um inimigo com esta arma para de perseguir e ataca, em tiles.
        /// Zero significa "use o alcance de detecção" — é o caso do projétil.</summary>
        public float EngageRangeTiles { get; }

        public float ProjectileSpeed { get; }
        public float ProjectileLifetime { get; }

        /// <summary>Segundos que o golpe atordoa o alvo. Só o martelo, e só na mão do jogador.</summary>
        public float StunSeconds { get; }

        /// <summary>Força com que o golpe arremessa o alvo. Só a espada, e só na mão do jogador.</summary>
        public float KnockbackForce { get; }

        /// <summary>Identidade visual: cor do inimigo que a empunha e do flash do golpe.</summary>
        public Color Tint { get; }

        public bool IsRanged => Kind == WeaponKind.Bow;

        public WeaponDefinition(WeaponKind kind, WeaponVariant variant, string displayName,
            float cooldown, float damage, float staminaCost,
            float reachTiles, float widthTiles, float engageRangeTiles,
            float projectileSpeed, float projectileLifetime, Color tint,
            float stunSeconds = 0f, float knockbackForce = 0f)
        {
            StunSeconds = stunSeconds;
            KnockbackForce = knockbackForce;
            Kind = kind;
            Variant = variant;
            DisplayName = displayName;
            Cooldown = cooldown;
            Damage = damage;
            StaminaCost = staminaCost;
            ReachTiles = reachTiles;
            WidthTiles = widthTiles;
            EngageRangeTiles = engageRangeTiles;
            ProjectileSpeed = projectileSpeed;
            ProjectileLifetime = projectileLifetime;
            Tint = tint;
        }

        /// <summary>
        /// Cópia com os números multiplicados. Serve para a mesma arma render menos na mão
        /// de um inimigo do que na do jogador, sem duplicar o catálogo.
        /// </summary>
        public WeaponDefinition Scaled(float damageMultiplier, float cooldownMultiplier,
            float staminaMultiplier, float projectileSpeedMultiplier, bool keepControlEffects,
            float projectileLifetimeMultiplier = 1f)
        {
            return new WeaponDefinition(
                Kind, Variant, DisplayName,
                Cooldown * cooldownMultiplier,
                Damage * damageMultiplier,
                StaminaCost * staminaMultiplier,
                ReachTiles, WidthTiles, EngageRangeTiles,
                ProjectileSpeed * projectileSpeedMultiplier,
                ProjectileLifetime * projectileLifetimeMultiplier,
                Tint,
                keepControlEffects ? StunSeconds : 0f,
                keepControlEffects ? KnockbackForce : 0f);
        }

        public override string ToString() => DisplayName;
    }
}
