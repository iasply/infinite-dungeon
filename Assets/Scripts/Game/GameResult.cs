using System.Collections.Generic;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>Como a última partida terminou.</summary>
    public enum GameResult
    {
        None,     // ainda não jogou nesta sessão
        Defeat,   // o jogador morreu
        Victory   // limpou a última sala da fase
    }

    /// <summary>
    /// Carrega o desfecho da partida através da troca de cena, para o menu conseguir
    /// dizer o que aconteceu. É estático porque nenhum objeto sobrevive ao LoadScene.
    /// </summary>
    public static class LastGameResult
    {
        public static GameResult Value { get; set; } = GameResult.None;
    }

    /// <summary>
    /// Armas que a última vitória acrescentou ao arsenal — só as INÉDITAS. Serve para o
    /// menu poder dizer "você trouxe isto" em vez de só somar ao acervo em silêncio.
    /// Estático pelo mesmo motivo do LastGameResult: nada sobrevive ao LoadScene.
    /// </summary>
    public static class LastRunSpoils
    {
        public static List<WeaponDefinition> Value { get; set; }
    }

    /// <summary>A arma que a última derrota tirou do acervo. Null se não havia o que perder.</summary>
    public static class LastRunLoss
    {
        public static WeaponDefinition Value { get; set; }
    }
}
