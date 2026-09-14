using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// As armas que o jogador já trouxe de volta de uma fase. Só entra aqui quem chegou
    /// ao fim — morrer não guarda nada, e é isso que dá peso a terminar o andar.
    ///
    /// Guardado como uma máscara de bits em PlayerPrefs: são 9 armas, então 9 bits dizem
    /// tudo. Vale entre partidas E entre sessões (fechar o jogo não apaga).
    /// </summary>
    public static class WeaponVault
    {
        private const string Key = "ProceduralHappy.WeaponVault";

        /// <summary>
        /// Garante o equipamento de partida: as três equilibradas, se o acervo estiver
        /// vazio. Sem isto o jogador sairia do menu de mãos vazias, já que a arma de cada
        /// partida deixou de ser sorteada e passou a sair do acervo.
        /// </summary>
        public static void EnsureStartingKit()
        {
            if (ProceduralHappy.Game.Cheats.UnlockEverything)
            {
                UnlockAll();
                return;
            }

            if (Mask != 0)
            {
                return;
            }

            var starting = new List<WeaponDefinition>();
            foreach (WeaponKind kind in (WeaponKind[])Enum.GetValues(typeof(WeaponKind)))
            {
                starting.Add(WeaponCatalog.Get(kind, WeaponVariant.Balanced));
            }

            Store(starting);
        }

        public static bool Contains(WeaponKind kind, WeaponVariant variant) =>
            (Mask & (1 << BitFor(kind, variant))) != 0;

        public static bool Contains(WeaponDefinition weapon) => Contains(weapon.Kind, weapon.Variant);

        /// <summary>Quantas das 9 armas já foram colecionadas.</summary>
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

        /// <summary>
        /// Guarda as armas trazidas da fase. Devolve só as que ainda não estavam lá, para
        /// quem quiser destacar o que é novidade.
        /// </summary>
        public static List<WeaponDefinition> Store(IEnumerable<WeaponDefinition> weapons)
        {
            var added = new List<WeaponDefinition>();
            if (weapons == null)
            {
                return added;
            }

            int mask = Mask;

            foreach (WeaponDefinition weapon in weapons)
            {
                if (weapon == null)
                {
                    continue;
                }

                int bit = 1 << BitFor(weapon.Kind, weapon.Variant);
                if ((mask & bit) != 0)
                {
                    continue; // já tinha: guardar de novo não muda nada
                }

                mask |= bit;
                added.Add(weapon);
            }

            Mask = mask;
            return added;
        }

        /// <summary>Tudo que foi colecionado, na ordem do catálogo.</summary>
        public static List<WeaponDefinition> Owned()
        {
            var owned = new List<WeaponDefinition>();

            for (int i = 0; i < WeaponCatalog.Count; i++)
            {
                WeaponDefinition weapon = WeaponCatalog.GetAt(i);
                if (Contains(weapon))
                {
                    owned.Add(weapon);
                }
            }

            return owned;
        }

        /// <summary>
        /// Tira esta arma do acervo. Devolve false — e não tira nada — quando ela é a
        /// ÚLTIMA: zerar o acervo apagaria de uma vez tudo que o jogador construiu, e uma
        /// derrota não pode custar isso.
        /// </summary>
        public static bool Remove(WeaponDefinition weapon)
        {
            if (weapon == null || !Contains(weapon) || Count <= 1)
            {
                return false;
            }

            Mask &= ~(1 << BitFor(weapon.Kind, weapon.Variant));
            return true;
        }

        /// <summary>Liga todos os bits de uma vez — as 9 armas. Usado pelo Cheats.</summary>
        public static void UnlockAll() => Mask = (1 << WeaponCatalog.Count) - 1;

        public static void Clear() => Mask = 0;

        private static int Mask
        {
            get => PlayerPrefs.GetInt(Key, 0);
            set
            {
                PlayerPrefs.SetInt(Key, value);
                PlayerPrefs.Save();
            }
        }

        // O índice no catálogo é o próprio bit — a ordem das armas é estável, então a
        // máscara continua significando a mesma coisa entre uma sessão e outra.
        private static int BitFor(WeaponKind kind, WeaponVariant variant) => (int)kind * 3 + (int)variant;
    }
}
