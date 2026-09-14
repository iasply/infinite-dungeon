using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// A habilidade de cada classe de arma. Uma instância só por habilidade, reaproveitada
    /// por todo mundo — elas não guardam estado, o que precisa variar viaja no
    /// <see cref="AbilityContext"/>.
    ///
    /// Jogador e inimigo pedem a habilidade aqui, então os dois usam exatamente a mesma:
    /// o inimigo de martelo investe igual ao jogador de martelo.
    /// </summary>
    public static class AbilityCatalog
    {
        private static readonly ISpecialAbility Volley = new ArrowVolleyAbility();
        private static readonly ISpecialAbility Charge = new HammerChargeAbility();
        private static readonly ISpecialAbility Whirlwind = new WhirlwindAbility();

        public static ISpecialAbility For(WeaponKind kind) => kind switch
        {
            WeaponKind.Bow => Volley,
            WeaponKind.Hammer => Charge,
            _ => Whirlwind
        };

        public static ISpecialAbility For(WeaponDefinition weapon) => For(weapon.Kind);
    }
}
