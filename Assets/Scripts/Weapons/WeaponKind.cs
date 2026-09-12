namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// As 3 armas do jogo. Definem a FORMA do ataque (o que ele acerta); o quão forte e
    /// rápida cada uma é vem da <see cref="WeaponVariant"/>.
    /// </summary>
    public enum WeaponKind
    {
        /// <summary>Arco: flecha de longo alcance, mira livre no mouse.</summary>
        Bow,

        /// <summary>Martelo: golpe 3x3 na frente.</summary>
        Hammer,

        /// <summary>Espada: golpe estreito de 3 blocos na frente.</summary>
        Sword
    }
}
