using UnityEngine;

namespace ProceduralHappy.Level
{
    /// <summary>
    /// Calcula quantos inimigos cada sala deve ter, de acordo com a posição dela no
    /// caminho gerado pelo Floor: a sala inicial nunca tem inimigo, a última sala
    /// (a mais funda do caminho, tipo boss) sempre tem exatamente 1, e as salas do
    /// meio sorteiam uma quantidade que escala com um teto crescente seguindo a
    /// sequência de Fibonacci a partir de 2 (2, 3, 5, 8, 13, ...).
    /// </summary>
    public static class EnemyScaling
    {
        public static int[] BuildRoomEnemyCounts(int roomCount)
        {
            var counts = new int[roomCount];
            if (roomCount == 0)
            {
                return counts;
            }

            counts[0] = 0; // sala inicial

            int lastIndex = roomCount - 1;
            int[] caps = BuildFibonacciCaps(Mathf.Max(0, roomCount - 2));

            for (int i = 1; i < lastIndex; i++)
            {
                int cap = caps[i - 1];
                counts[i] = Random.Range(1, cap + 1);
            }

            if (lastIndex > 0)
            {
                counts[lastIndex] = 1; // última sala (boss)
            }

            return counts;
        }

        private static int[] BuildFibonacciCaps(int count)
        {
            var result = new int[count];
            int a = 2;
            int b = 3;

            for (int i = 0; i < count; i++)
            {
                result[i] = a;
                int next = a + b;
                a = b;
                b = next;
            }

            return result;
        }
    }
}
