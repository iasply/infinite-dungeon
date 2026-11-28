using Fusion;
using UnityEngine;

namespace ProceduralHappy.Net
{
    /// <summary>
    /// Estado da partida online, num lugar só e sem depender de cena. É o que o resto do
    /// jogo consulta para saber "estou online?" sem conhecer o Fusion.
    /// </summary>
    public static class NetSession
    {
        /// <summary>O runner do Fusion desta partida; null no jogo solo.</summary>
        public static NetworkRunner Runner { get; set; }

        /// <summary>Código da sala digitado pelo jogador. É também o nome da sessão no Photon.</summary>
        public static string RoomCode { get; set; } = string.Empty;

        /// <summary>
        /// Sala da fase em que o jogador local está agora. O avatar a publica para que cada
        /// cliente só desenhe os outros jogadores que estão na MESMA sala que ele.
        /// </summary>
        public static Vector2Int LocalRoom { get; set; }

        /// <summary>PvP 1x1 por enquanto: dois slots, cada um com o seu lobby numa ponta do andar.</summary>
        public const int MaxPlayers = 2;

        /// <summary>O andar online: lobby do jogador 1, arena, lobby do jogador 2.</summary>
        public const int RoomCount = 3;

        /// <summary>Abates para vencer a partida.</summary>
        public const int KillsToWin = 5;

        /// <summary>
        /// A sala do meio, onde se luta. Fora dela ninguém é acertável: os lobbies são zona
        /// segura, e é lá que o arsenal pode ser trocado.
        /// </summary>
        public static Vector2Int ArenaRoom { get; set; }

        public static bool InArena => LocalRoom == ArenaRoom;

        public static bool IsOnline => Runner != null;

        /// <summary>
        /// Semente da fase, derivada do código da sala: todo mundo que entra no mesmo código
        /// gera o mesmo andar, sem precisar trocar nenhuma mensagem. FNV-1a em vez de
        /// string.GetHashCode porque este último não tem garantia de dar o mesmo valor em
        /// máquinas ou execuções diferentes.
        /// </summary>
        public static int Seed
        {
            get
            {
                unchecked
                {
                    uint hash = 2166136261u;
                    foreach (char c in RoomCode)
                    {
                        hash = (hash ^ c) * 16777619u;
                    }

                    return (int)hash;
                }
            }
        }
    }
}
