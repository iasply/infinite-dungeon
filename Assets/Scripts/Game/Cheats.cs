namespace ProceduralHappy.Game
{
    /// <summary>
    /// Interruptores de teste. Ficam todos aqui, num arquivo só, para nunca haver dúvida
    /// sobre o que está ligado — uma flag espalhada dentro de um sistema qualquer é a que
    /// alguém esquece ligada.
    ///
    /// Mexa aqui e volte ao Unity: ele recompila sozinho, sem precisar sair do Play.
    ///
    /// São campos, e não "const", por dois motivos: com const o compilador marca o outro
    /// lado de cada if como código inacessível e enche a compilação de avisos; e os testes
    /// precisam poder desligá-los, senão um interruptor esquecido ligado faria a suíte
    /// inteira medir um jogo diferente do que ela pensa estar medindo.
    /// </summary>
    public static class Cheats
    {
        /// <summary>
        /// Com isto ligado o acervo já vem com TODAS as armas e armaduras, e continua
        /// assim mesmo depois de morrer (a perda por morte é refeita a cada partida).
        /// Serve para testar as 9 armas e as 3 armaduras sem ter que colecioná-las.
        /// </summary>
        public static bool UnlockEverything = true;

        /// <summary>
        /// Com isto ligado a barra de adrenalina começa cheia e enche de novo na hora,
        /// para dar pra testar as habilidades especiais sem esperar a carga.
        /// </summary>
        public static bool InstantAdrenaline = false;
    }
}
