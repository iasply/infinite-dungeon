using UnityEngine;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Estatísticas do jogador ao longo de toda a jogatina — não só desta partida. Mesmo
    /// esquema do <see cref="Weapons.WeaponVault"/>: um contador por PlayerPrefs, sobrevive
    /// entre partidas e entre sessões (fechar o jogo não zera nada).
    /// </summary>
    public static class GameStats
    {
        private const string GamesKey = "ProceduralHappy.Stats.Games";
        private const string VictoriesKey = "ProceduralHappy.Stats.Victories";
        private const string DeathsKey = "ProceduralHappy.Stats.Deaths";
        private const string RoomsClearedKey = "ProceduralHappy.Stats.RoomsCleared";
        private const string EnemiesKilledKey = "ProceduralHappy.Stats.EnemiesKilled";
        private const string BossesDefeatedKey = "ProceduralHappy.Stats.BossesDefeated";

        public static int GamesPlayed => Get(GamesKey);
        public static int Victories => Get(VictoriesKey);
        public static int Deaths => Get(DeathsKey);
        public static int RoomsCleared => Get(RoomsClearedKey);
        public static int EnemiesKilled => Get(EnemiesKilledKey);
        public static int BossesDefeated => Get(BossesDefeatedKey);

        /// <summary>Um clique em "Jogar" é uma partida — termine ela ou não.</summary>
        public static void AddGameStarted() => Increment(GamesKey);

        public static void AddVictory() => Increment(VictoriesKey);

        public static void AddDeath() => Increment(DeathsKey);

        public static void AddRoomCleared() => Increment(RoomsClearedKey);

        public static void AddEnemyKilled() => Increment(EnemiesKilledKey);

        public static void AddBossDefeated() => Increment(BossesDefeatedKey);

        private static int Get(string key) => PlayerPrefs.GetInt(key, 0);

        private static void Increment(string key)
        {
            PlayerPrefs.SetInt(key, Get(key) + 1);
            PlayerPrefs.Save();
        }
    }
}
