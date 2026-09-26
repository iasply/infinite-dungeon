using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// O golpe especial EXTRA de cada chefe, além da habilidade da arma que ele já divide
    /// com o jogador e com o inimigo comum (ver <see cref="AbilityCatalog"/>). Só o chefe
    /// tem dois golpes especiais pra sortear — é o que evita a luta virar "o mesmo golpe
    /// toda vez que a barra enche", sem dar a mesma variedade pro inimigo comum, que já é
    /// resolvido rápido demais para precisar disso.
    /// </summary>
    public static class BossMoveset
    {
        private static readonly ISpecialAbility HunterRain = new HunterRainAbility();
        private static readonly ISpecialAbility ColossusShockwave = new ColossusShockwaveAbility();

        // O Rodopio era a especial comum da espada; virou exclusiva do Duelista quando o
        // corte comum passou a ser em meia lua (ver SwordDashAbility, a nova especial
        // compartilhada) — cobrir "os lados" deixou de ser a lacuna que só ele resolvia.
        private static readonly ISpecialAbility DuelistWhirlwind = new WhirlwindAbility();

        private static ISpecialAbility ExtraFor(WeaponKind kind) => kind switch
        {
            WeaponKind.Bow => HunterRain,
            WeaponKind.Hammer => ColossusShockwave,
            _ => DuelistWhirlwind
        };

        /// <summary>
        /// Sorteia, metade a metade, entre a habilidade normal da arma e a extra do chefe.
        /// Chamado só quando quem vai usar a habilidade É um chefe.
        /// </summary>
        public static ISpecialAbility Random(WeaponKind kind) =>
            UnityEngine.Random.value < 0.5f ? AbilityCatalog.For(kind) : ExtraFor(kind);
    }
}
