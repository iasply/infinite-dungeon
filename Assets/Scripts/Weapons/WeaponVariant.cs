namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// Como a mesma arma foi forjada. O eixo é sempre o mesmo: quanto mais lenta, mais
    /// dano e mais estamina por golpe. O dano por segundo fica parecido entre as três —
    /// o que muda é o ritmo (muitos golpes baratos x poucos golpes caros).
    /// </summary>
    public enum WeaponVariant
    {
        /// <summary>Leve: golpe barato e fraco, cadência alta.</summary>
        Swift,

        /// <summary>Equilibrada: o balanceamento original do jogo.</summary>
        Balanced,

        /// <summary>Pesada: golpe caro e forte, cadência baixa.</summary>
        Heavy
    }
}
