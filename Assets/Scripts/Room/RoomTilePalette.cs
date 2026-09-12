using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Cor associada a cada valor de tile. Fonte única usada tanto pelo editor de
    /// presets quanto pelos visualizadores/gameplay em runtime.
    /// </summary>
    public static class RoomTilePalette
    {
        // Parede e buraco eram os dois quase pretos e se confundiam. A separação agora é
        // de CLARIDADE, não de matiz: a parede é uma pedra cinza-média, bem acima do
        // fundo, e o buraco é o ponto mais escuro da tela inteira — o que também é o que
        // faz ele parecer um vazio no chão, e não um bloco desenhado por cima dele.
        public static readonly Color Wall = new Color(0.30f, 0.29f, 0.33f);   // 0 - parede: pedra cinza
        public static readonly Color Floor = new Color(0.85f, 0.83f, 0.78f);  // 1 - chão: bege claro
        public static readonly Color Door = new Color(0.95f, 0.65f, 0.15f);   // 2 - porta: âmbar
        public static readonly Color Enemy = new Color(0.82f, 0.15f, 0.15f);  // 3 - inimigo: vermelho
        public static readonly Color Pit = new Color(0.03f, 0.02f, 0.06f);    // 4 - buraco: vazio, quase preto

        public static Color GetColor(int tileValue)
        {
            return (RoomTile)tileValue switch
            {
                RoomTile.Wall => Wall,
                RoomTile.Floor => Floor,
                RoomTile.Door => Door,
                RoomTile.Enemy => Enemy,
                RoomTile.Pit => Pit,
                _ => Color.magenta
            };
        }
    }
}
