using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Um chefe: o inimigo que fecha o andar. Imutável, como a WeaponDefinition.
    ///
    /// Um chefe não é "um inimigo com mais vida" — cada um leva ao extremo a arma que
    /// empunha, e é a arma dele que dita como a luta é. Os números aqui existem para
    /// dizer ISSO, não para inflar: o que muda a briga é ele usar a habilidade especial o
    /// tempo todo e, no caso do arco, recuar em vez de encostar.
    /// </summary>
    public sealed class BossDefinition
    {
        public WeaponKind Kind { get; }
        public string DisplayName { get; }

        /// <summary>Quantas vezes a vida de um inimigo comum.</summary>
        public float HealthMultiplier { get; }

        /// <summary>Multiplica o dano da arma dele, por cima da escala normal de inimigo.</summary>
        public float DamageMultiplier { get; }

        /// <summary>Tamanho do corpo. Moderado de propósito: ele luta numa sala, mas o
        /// colisor cresce junto e um corpo grande demais fica preso nas quinas.</summary>
        public float Scale { get; }

        /// <summary>O quão mais rápido a adrenalina dele enche — é o que faz a habilidade
        /// especial ser a assinatura da luta, e não um acidente raro.</summary>
        public float AdrenalineMultiplier { get; }

        /// <summary>
        /// Distância, em tiles, abaixo da qual ele RECUA em vez de perseguir. Zero para
        /// quem quer encostar. É o que separa uma luta de "fuja dele" de uma de "alcance-o".
        /// </summary>
        public float RetreatTiles { get; }

        public Color Tint { get; }

        public BossDefinition(WeaponKind kind, string displayName, float healthMultiplier,
            float damageMultiplier, float scale, float adrenalineMultiplier, float retreatTiles, Color tint)
        {
            Kind = kind;
            DisplayName = displayName;
            HealthMultiplier = healthMultiplier;
            DamageMultiplier = damageMultiplier;
            Scale = scale;
            AdrenalineMultiplier = adrenalineMultiplier;
            RetreatTiles = retreatTiles;
            Tint = tint;
        }

        public override string ToString() => DisplayName;
    }
}
