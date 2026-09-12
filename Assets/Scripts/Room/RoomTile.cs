namespace ProceduralHappy.Room
{
    /// <summary>
    /// Valor de cada célula na matriz de um preset de sala.
    /// Wall/Floor/Door são desenhados no preset; Enemy e Pit só aparecem em runtime,
    /// decididos pela geração da fase.
    /// </summary>
    public enum RoomTile
    {
        Wall = 0,
        Floor = 1,
        Door = 2,
        Enemy = 3,

        /// <summary>Buraco no chão: o tiro passa por cima, mas nenhum personagem atravessa.</summary>
        Pit = 4
    }
}
