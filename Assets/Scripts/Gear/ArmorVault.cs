using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// As armaduras que o jogador já trouxe de volta de uma fase, e qual delas ele vai
    /// vestir na próxima. Gêmeo do WeaponVault, com uma diferença: armadura é um slot só,
    /// então o acervo e a escolha moram juntos — no máximo 3 opções, uma por classe.
    ///
    /// Máscara de bits em PlayerPrefs: vale entre partidas E entre sessões.
    /// </summary>
    public static class ArmorVault
    {
        private const string OwnedKey = "ProceduralHappy.ArmorVault";
        private const string ChosenKey = "ProceduralHappy.ArmorChosen";

        /// <summary>
        /// Garante o equipamento de partida. Sem isto o jogador sairia do menu sem nada
        /// depois de a geração aleatória ter sido removida.
        /// </summary>
        public static void EnsureStartingKit()
        {
            if (ProceduralHappy.Game.Cheats.UnlockEverything)
            {
                UnlockAll();
                return;
            }

            if (Mask == 0)
            {
                Store(ArmorCatalog.Get(ArmorCatalog.Starting));
            }
        }

        /// <summary>Liga todos os bits de uma vez — as 3 armaduras. Usado pelo Cheats.</summary>
        public static void UnlockAll() => Mask = (1 << ArmorCatalog.Count) - 1;

        /// <summary>
        /// Tira esta armadura do acervo. Recusa quando é a última, pelo mesmo motivo das
        /// armas — e porque entrar numa fase sem armadura não é um estado que exista.
        /// </summary>
        public static bool Remove(ArmorDefinition armor)
        {
            if (armor == null || !Contains(armor) || Count <= 1)
            {
                return false;
            }

            Mask &= ~(1 << (int)armor.Class);
            return true;
        }

        public static bool Contains(ArmorClass armorClass) => (Mask & (1 << (int)armorClass)) != 0;

        public static bool Contains(ArmorDefinition armor) => Contains(armor.Class);

        public static int Count
        {
            get
            {
                int mask = Mask;
                int count = 0;

                while (mask != 0)
                {
                    count += mask & 1;
                    mask >>= 1;
                }

                return count;
            }
        }

        /// <summary>Guarda a armadura e diz se ela era inédita.</summary>
        public static bool Store(ArmorDefinition armor)
        {
            if (armor == null || Contains(armor))
            {
                return false;
            }

            Mask |= 1 << (int)armor.Class;
            return true;
        }

        public static List<ArmorDefinition> Owned()
        {
            var owned = new List<ArmorDefinition>();

            for (int i = 0; i < ArmorCatalog.Count; i++)
            {
                ArmorDefinition armor = ArmorCatalog.GetAt(i);
                if (Contains(armor))
                {
                    owned.Add(armor);
                }
            }

            return owned;
        }

        /// <summary>
        /// A armadura escolhida para a próxima fase. Validada contra o acervo: se ela não
        /// estiver mais lá, a primeira que estiver serve — nunca se entra numa fase pelado.
        /// </summary>
        public static ArmorDefinition Chosen
        {
            get
            {
                EnsureStartingKit();

                int stored = PlayerPrefs.GetInt(ChosenKey, -1);
                if (stored >= 0 && stored < ArmorCatalog.Count && Contains((ArmorClass)stored))
                {
                    return ArmorCatalog.Get((ArmorClass)stored);
                }

                List<ArmorDefinition> owned = Owned();
                return owned.Count > 0 ? owned[0] : ArmorCatalog.Get(ArmorCatalog.Starting);
            }
        }

        public static bool IsChosen(ArmorDefinition armor) => Chosen.Class == armor.Class;

        /// <summary>Escolhe esta armadura. Diferente das armas, não dá pra desfazer: sempre se veste uma.</summary>
        public static void Choose(ArmorDefinition armor)
        {
            if (armor == null || !Contains(armor))
            {
                return;
            }

            PlayerPrefs.SetInt(ChosenKey, (int)armor.Class);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            Mask = 0;
            PlayerPrefs.SetInt(ChosenKey, -1);
            PlayerPrefs.Save();
        }

        private static int Mask
        {
            get => PlayerPrefs.GetInt(OwnedKey, 0);
            set
            {
                PlayerPrefs.SetInt(OwnedKey, value);
                PlayerPrefs.Save();
            }
        }
    }
}
