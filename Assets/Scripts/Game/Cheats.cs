using System;
using UnityEngine;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Interruptores de teste. Ficam todos aqui, num arquivo só, para nunca haver dúvida
    /// sobre o que está ligado — uma flag espalhada dentro de um sistema qualquer é a que
    /// alguém esquece ligada.
    ///
    /// Só existem no Editor, em Development Build e na Release com cheats (define CHEATS_ENABLED, sem logs de dev). Na build de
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
        private const string JumpBossKey = "ProceduralHappy.Cheat.JumpToBoss";
        private const string InfiniteHealthKey = "ProceduralHappy.Cheat.InfiniteHealth";
        private const string InfiniteStaminaKey = "ProceduralHappy.Cheat.InfiniteStamina";

#if UNITY_EDITOR || DEVELOPMENT_BUILD || CHEATS_ENABLED
        /// <summary>Se esta build oferece cheats (Editor, Development Build ou Release com CHEATS_ENABLED).</summary>
        public static bool Available => true;
#else
        /// <summary>Se esta build oferece cheats (Editor, Development Build ou Release com CHEATS_ENABLED).</summary>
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

        /// <summary>Com isto ligado, a tecla B pula direto para a sala do chefe.</summary>
        public static bool JumpToBossKey = LoadSaved(JumpBossKey);

        /// <summary>Com isto ligado o jogador não perde vida. Nasce desligado.</summary>
        public static bool InfiniteHealth = LoadSaved(InfiniteHealthKey, defaultOn: false);

        /// <summary>Com isto ligado nada gasta a estamina do jogador. Nasce desligado.</summary>
        public static bool InfiniteStamina = LoadSaved(InfiniteStaminaKey, defaultOn: false);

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
            new Entry("Tecla B: ir ao chefe", "B pula direto para a sala do chefe",
                () => JumpToBossKey, v => Save(JumpBossKey, JumpToBossKey = v)),
            new Entry("Vida infinita", "o jogador não perde vida",
                () => InfiniteHealth, v => Save(InfiniteHealthKey, InfiniteHealth = v)),
            new Entry("Stamina infinita", "ataque e dash não gastam estamina",
                () => InfiniteStamina, v => Save(InfiniteStaminaKey, InfiniteStamina = v)),
        };

        /// <summary>
        /// Um número que dá para ajustar no menu de cheats. Fora do Editor/Development
        /// Build o valor é sempre o padrão e nunca lê nem grava PlayerPrefs — o jogo de
        /// mercado roda exatamente com os números de fábrica.
        /// </summary>
        public sealed class Tunable
        {
            public readonly string Name;
            public readonly string Description;
            public readonly string Unit;
            public readonly float Default;
            public readonly float Min;
            public readonly float Max;
            public readonly float Step;

            private readonly string key;

            /// <summary>Valor atual, em cache: é lido todo quadro pela IA, e PlayerPrefs a cada leitura seria caro.</summary>
            public float Value { get; private set; }

            public Tunable(string id, string name, string description, string unit,
                float defaultValue, float min, float max, float step)
            {
                key = "ProceduralHappy.Tune." + id;
                Name = name;
                Description = description;
                Unit = unit;
                Default = defaultValue;
                Min = min;
                Max = max;
                Step = step;
                Value = Available ? Clamp(PlayerPrefs.GetFloat(key, defaultValue)) : defaultValue;
            }

            public void Set(float value)
            {
                Value = Clamp(value);

                if (Available)
                {
                    PlayerPrefs.SetFloat(key, Value);
                    PlayerPrefs.Save();
                }
            }

            public void Reset() => Set(Default);

            public void Nudge(int direction) => Set(Value + direction * Step);

            private float Clamp(float value) =>
                Mathf.Clamp(Mathf.Round(value / Step) * Step, Min, Max);
        }

        // --- IA dos inimigos: os números da seção "IA" do menu -----------------------------

        /// <summary>Até onde o arqueiro enxerga o jogador.</summary>
        public static readonly Tunable SightRange = new Tunable("SightRange", "Visão do arqueiro",
            "até onde ele enxerga e atira", "blocos", 20f, 5f, 40f, 1f);

        /// <summary>Quanto tempo a flecha do inimigo voa, em relação ao normal. Vale a partir do próximo inimigo gerado.</summary>
        public static readonly Tunable ArrowLifetime = new Tunable("ArrowLifetime", "Duração da flecha",
            "multiplicador (vale p/ novos inimigos)", "x", 1.6f, 1f, 3f, 0.1f);

        /// <summary>Fração da antecipação de mira aplicada. 0 = mira onde você está; 1 = mira perfeita.</summary>
        public static readonly Tunable AimLead = new Tunable("AimLead", "Mira antecipada",
            "0 = mira onde você está, 1 = perfeita", "", 0.85f, 0f, 1f, 0.05f);

        /// <summary>Quanto à frente, no máximo, o inimigo projeta o seu movimento.</summary>
        public static readonly Tunable AimLeadMax = new Tunable("AimLeadMax", "Antecipação máxima",
            "o quanto à frente ele projeta", "s", 0.6f, 0.1f, 1.5f, 0.1f);

        /// <summary>Distância máxima em que o corpo a corpo faz a arrancada.</summary>
        public static readonly Tunable LungeRange = new Tunable("LungeRange", "Alcance da arrancada",
            "distância máxima para arrancar", "blocos", 10f, 3f, 20f, 1f);

        /// <summary>Menor espera entre arrancadas.</summary>
        public static readonly Tunable LungeMinInterval = new Tunable("LungeMinInterval", "Arrancada: espera mín.",
            "menor tempo entre arrancadas", "s", 2.2f, 0.5f, 8f, 0.1f);

        /// <summary>Maior espera entre arrancadas.</summary>
        public static readonly Tunable LungeMaxInterval = new Tunable("LungeMaxInterval", "Arrancada: espera máx.",
            "maior tempo entre arrancadas", "s", 4.5f, 0.5f, 12f, 0.1f);

        /// <summary>Raio em que os inimigos punem o fim do dash do jogador. 0 desliga.</summary>
        public static readonly Tunable DashPunishRange = new Tunable("DashPunishRange", "Punir dash: alcance",
            "0 = ignoram o seu dash", "blocos", 7f, 0f, 15f, 1f);

        /// <summary>Maior atraso (sorteado) entre o fim do dash do jogador e a reação do inimigo.</summary>
        public static readonly Tunable DashReaction = new Tunable("DashReaction", "Punir dash: reação",
            "maior atraso para reagir", "s", 0.2f, 0.05f, 1f, 0.05f);

        // --- Chefes ------------------------------------------------------------------------

        /// <summary>Dano do chefe em relação à arma do jogador (antes do multiplicador de cada chefe). O inimigo comum fica em 0,6.</summary>
        public static readonly Tunable BossDamage = new Tunable("BossDamage", "Chefe: dano",
            "fração do dano da arma do jogador", "x", 0.85f, 0.3f, 2f, 0.05f);

        /// <summary>Recarga entre golpes do chefe. O inimigo comum fica em 1,5.</summary>
        public static readonly Tunable BossCooldown = new Tunable("BossCooldown", "Chefe: recarga",
            "menor = ataca mais rápido", "x", 1f, 0.4f, 2f, 0.05f);

        /// <summary>Multiplicador da vida do chefe, por cima do de cada chefe.</summary>
        public static readonly Tunable BossHealth = new Tunable("BossHealth", "Chefe: vida",
            "multiplica a vida de cada chefe", "x", 1.5f, 0.5f, 4f, 0.1f);

        /// <summary>Multiplicador da velocidade de perseguição do chefe.</summary>
        public static readonly Tunable BossSpeed = new Tunable("BossSpeed", "Chefe: velocidade",
            "multiplica a velocidade de perseguição", "x", 1.5f, 0.5f, 3f, 0.1f);

        /// <summary>Fração do atordoamento do martelo que vale contra o chefe. 0 = imune.</summary>
        public static readonly Tunable BossStun = new Tunable("BossStun", "Chefe: atordoamento",
            "0 = imune ao martelo, 1 = normal", "x", 0.4f, 0f, 1f, 0.1f);

        /// <summary>Escala do intervalo de arrancada do chefe (menor = mais frequente).</summary>
        public static readonly Tunable BossLunge = new Tunable("BossLunge", "Chefe: arrancadas",
            "menor = arranca com mais frequência", "x", 0.6f, 0.2f, 1.5f, 0.1f);

        /// <summary>Abaixo desta fração de vida o chefe entra em fúria. 0 desliga.</summary>
        public static readonly Tunable EnrageHealth = new Tunable("EnrageHealth", "Fúria: vida abaixo de",
            "0 = sem fúria", "", 0.5f, 0f, 1f, 0.05f);

        /// <summary>Quanto a fúria acelera o chefe: velocidade, golpes, arrancadas e adrenalina.</summary>
        public static readonly Tunable EnrageBoost = new Tunable("EnrageBoost", "Fúria: intensidade",
            "aceleração geral do chefe", "x", 1.4f, 1f, 2.5f, 0.1f);

        public static readonly Tunable[] AllTunables =
        {
            SightRange, ArrowLifetime, AimLead, AimLeadMax,
            LungeRange, LungeMinInterval, LungeMaxInterval,
            DashPunishRange, DashReaction,
            BossDamage, BossCooldown, BossHealth, BossSpeed, BossStun, BossLunge,
            EnrageHealth, EnrageBoost,
        };

        public static void ResetTunables()
        {
            foreach (Tunable tunable in AllTunables)
            {
                tunable.Reset();
            }
        }

        private static void Save(string key, bool value)
        {
            if (!Available)
            {
                return;
            }

            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Padrão ligado nos builds de dev (o que o projeto já tinha); os de invencibilidade nascem desligados.
        private static bool LoadSaved(string key, bool defaultOn = true) =>
            Available && PlayerPrefs.GetInt(key, defaultOn ? 1 : 0) == 1;
    }
}
