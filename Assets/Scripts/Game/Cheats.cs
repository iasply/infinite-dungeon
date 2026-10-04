using System;
using UnityEngine;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Interruptores de teste. Ficam todos aqui, num arquivo só, para nunca haver dúvida
    /// sobre o que está ligado — uma flag espalhada dentro de um sistema qualquer é a que
    /// alguém esquece ligada.
    ///
    /// Só existem no Editor e em build de desenvolvimento (Development Build). Na build de
    /// mercado <see cref="Available"/> é falso: as flags ficam sempre desligadas, o menu não
    /// mostra o botão e nem o PlayerPrefs é lido. Nos builds de dev o menu de cheats liga e
    /// desliga cada um separadamente, e a escolha fica guardada entre sessões.
    ///
    /// São campos, e não "const", por dois motivos: com const o compilador marca o outro
    /// lado de cada if como código inacessível e enche a compilação de avisos; e os testes
    /// precisam poder desligá-los, senão um interruptor esquecido ligado faria a suíte
    /// inteira medir um jogo diferente do que ela pensa estar medindo.
    /// </summary>
    public static class Cheats
    {
        private const string UnlockKey = "ProceduralHappy.Cheat.UnlockEverything";
        private const string AdrenalineKey = "ProceduralHappy.Cheat.InstantAdrenaline";
        private const string RegenerateKey = "ProceduralHappy.Cheat.RegenerateLevel";

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Se esta build oferece cheats (Editor e Development Build).</summary>
        public static bool Available => true;
#else
        /// <summary>Se esta build oferece cheats (Editor e Development Build).</summary>
        public static bool Available => false;
#endif

        /// <summary>
        /// Com isto ligado o acervo já vem com TODAS as armas e armaduras, e continua
        /// assim mesmo depois de morrer (a perda por morte é refeita a cada partida).
        /// Serve para testar as 9 armas e as 3 armaduras sem ter que colecioná-las.
        /// </summary>
        public static bool UnlockEverything = LoadSaved(UnlockKey);

        /// <summary>
        /// Com isto ligado a barra de adrenalina começa cheia e enche de novo na hora,
        /// para dar pra testar as habilidades especiais sem esperar a carga.
        /// </summary>
        public static bool InstantAdrenaline = LoadSaved(AdrenalineKey);

        /// <summary>Com isto ligado, a tecla R gera uma fase nova do zero durante o jogo.</summary>
        public static bool RegenerateLevelKey = LoadSaved(RegenerateKey);

        /// <summary>Um cheat como o menu o enxerga: nome, descrição e como ler/mudar.</summary>
        public readonly struct Entry
        {
            public readonly string Name;
            public readonly string Description;
            public readonly Func<bool> Get;
            public readonly Action<bool> Set;

            public Entry(string name, string description, Func<bool> get, Action<bool> set)
            {
                Name = name;
                Description = description;
                Get = get;
                Set = set;
            }
        }

        /// <summary>Todos os cheats, na ordem em que aparecem no menu.</summary>
        public static readonly Entry[] All =
        {
            new Entry("Tudo desbloqueado", "todas as armas e armaduras no arsenal",
                () => UnlockEverything, v => Save(UnlockKey, UnlockEverything = v)),
            new Entry("Adrenalina instantânea", "barra sempre cheia para usar as ultimates",
                () => InstantAdrenaline, v => Save(AdrenalineKey, InstantAdrenaline = v)),
            new Entry("Tecla R: nova fase", "R gera uma fase nova durante o jogo",
                () => RegenerateLevelKey, v => Save(RegenerateKey, RegenerateLevelKey = v)),
        };

        private static void Save(string key, bool value)
        {
            if (!Available)
            {
                return;
            }

            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Padrão ligado nos builds de dev: é o comportamento que o projeto já tinha.
        private static bool LoadSaved(string key) => Available && PlayerPrefs.GetInt(key, 1) == 1;
    }
}
