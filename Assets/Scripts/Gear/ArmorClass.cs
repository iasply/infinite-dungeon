namespace ProceduralHappy.Gear
{
    /// <summary>
    /// As 3 armaduras. O eixo é sempre o mesmo: quanto mais pesada, menos dano entra e
    /// mais devagar você anda e recupera fôlego. Nenhuma mexe na vida máxima.
    /// </summary>
    public enum ArmorClass
    {
        /// <summary>Leve: quase não apara, mas anda rápido e recupera estamina rápido.</summary>
        Light,

        /// <summary>Equilibrada: o meio do caminho.</summary>
        Balanced,

        /// <summary>Pesada: apara muito, mas anda devagar e recupera estamina devagar.</summary>
        Heavy
    }
}
