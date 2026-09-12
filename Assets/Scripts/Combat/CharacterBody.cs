namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Tamanho do corpo de qualquer personagem — jogador e inimigos usam o MESMO valor.
    ///
    /// Isto é regra de jogo, não detalhe de configuração: se um corpo for maior que o
    /// outro, um passa por corredores que o outro não passa, e o mapa deixa de ser justo.
    /// O colisor do inimigo nascia com o raio padrão do Unity (0.5 = um tile inteiro de
    /// diâmetro), então ele não cabia em passagem de 1 bloco e o jogador cabia.
    /// </summary>
    public static class CharacterBody
    {
        /// <summary>Raio do colisor. 0.35 dá 0.7 de diâmetro: folga de 0.3 num corredor de 1 tile.</summary>
        public const float Radius = 0.35f;
    }
}
