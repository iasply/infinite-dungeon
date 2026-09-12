using System;
using UnityEngine;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// O set que o jogador escolheu levar para a próxima fase: uma arma de cada forma,
    /// escolhida entre as que ele já tem no <see cref="WeaponVault"/>.
    ///
    /// Toda leitura é validada contra o acervo: uma arma escolhida e depois perdida (morrer
    /// custa uma) simplesmente deixa de estar escolhida, em vez de virar um set inválido.
    /// </summary>
    public static class WeaponLoadout
    {
        private const string KeyPrefix = "ProceduralHappy.Loadout.";
        private const int NotChosen = -1;

        /// <summary>
        /// A variação escolhida para essa forma, ou null se nenhuma foi escolhida — ou se
        /// a escolhida não está mais no acervo.
        /// </summary>
        public static WeaponDefinition Chosen(WeaponKind kind)
        {
            int stored = PlayerPrefs.GetInt(KeyFor(kind), NotChosen);
            if (stored < 0 || stored >= 3)
            {
                return null;
            }

            var variant = (WeaponVariant)stored;
            return WeaponVault.Contains(kind, variant) ? WeaponCatalog.Get(kind, variant) : null;
        }

        /// <summary>
        /// A arma que o jogador VAI levar desta forma: a escolhida, ou a primeira que ele
        /// tiver dela se não escolheu nenhuma. Nunca null — o acervo sempre tem ao menos
        /// o kit inicial, e entrar numa fase sem arma não é um estado válido.
        /// </summary>
        public static WeaponDefinition ForBattle(WeaponKind kind)
        {
            WeaponVault.EnsureStartingKit();

            WeaponDefinition chosen = Chosen(kind);
            if (chosen != null)
            {
                return chosen;
            }

            foreach (WeaponVariant variant in (WeaponVariant[])Enum.GetValues(typeof(WeaponVariant)))
            {
                if (WeaponVault.Contains(kind, variant))
                {
                    return WeaponCatalog.Get(kind, variant);
                }
            }

            // perdeu todas desta forma: a equilibrada é o piso, nunca se entra desarmado
            return WeaponCatalog.Get(kind, WeaponVariant.Balanced);
        }

        public static bool IsChosen(WeaponDefinition weapon)
        {
            WeaponDefinition chosen = Chosen(weapon.Kind);
            return chosen != null && chosen.Variant == weapon.Variant;
        }

        /// <summary>
        /// Escolhe esta arma para a forma dela, substituindo a anterior — é sempre uma de
        /// cada tipo. Escolher a que já estava escolhida desfaz a escolha.
        /// </summary>
        public static void Choose(WeaponDefinition weapon)
        {
            if (weapon == null || !WeaponVault.Contains(weapon))
            {
                return; // não dá pra levar o que não se tem
            }

            int value = IsChosen(weapon) ? NotChosen : (int)weapon.Variant;

            PlayerPrefs.SetInt(KeyFor(weapon.Kind), value);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            foreach (WeaponKind kind in (WeaponKind[])Enum.GetValues(typeof(WeaponKind)))
            {
                PlayerPrefs.SetInt(KeyFor(kind), NotChosen);
            }

            PlayerPrefs.Save();
        }

        private static string KeyFor(WeaponKind kind) => KeyPrefix + (int)kind;
    }
}
