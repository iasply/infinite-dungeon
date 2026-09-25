namespace ProceduralHappy.Level
{
    /// <summary>
    /// Quantos inimigos cada sala do andar recebe, pela posição dela no caminho.
    ///
    /// A regra é uma reta: cada sala tem um inimigo a mais que a anterior. A segunda sala
    /// (a primeira com luta) começa em 3, a terceira tem 4, e assim por diante.
    ///
    /// Antes o teto crescia pela sequência de Fibonacci e a quantidade era SORTEADA até
    /// ele. Isso tinha dois problemas: a sétima sala podia vir com 13 inimigos de uma vez,
    /// e duas partidas na mesma profundidade podiam ser 1 inimigo ou 13 — a dificuldade
    /// não era uma curva, era um dado. A reta é previsível e sobe devagar, que é o que dá
    /// para o jogador aprender o ritmo do andar.
    ///
    /// Duas salas ficam fora da conta:
    ///   - a inicial, que nunca tem ninguém: o jogador precisa de um lugar para respirar;
    ///   - a última, que tem exatamente 1 — o chefe. Ele já vale por vários, e encher a
    ///     sala dele diluiria a luta que ele deveria ser.
    /// </summary>
    public static class EnemyScaling
    {
        /// <summary>Quantos inimigos a primeira sala com luta recebe.</summary>
        private const int FirstFightCount = 3;

        public static int[] BuildRoomEnemyCounts(int roomCount)
        {
            var counts = new int[roomCount];
            if (roomCount == 0)
            {
                return counts;
            }

            counts[0] = 0; // sala inicial

            int lastIndex = roomCount - 1;

            for (int i = 1; i < lastIndex; i++)
            {
                // i = 1 é a segunda sala. Daí em diante, +1 por sala.
                counts[i] = FirstFightCount + (i - 1);
            }

            if (lastIndex > 0)
            {
                counts[lastIndex] = 1; // última sala: o chefe, sozinho
            }

            return counts;
        }
    }
}
