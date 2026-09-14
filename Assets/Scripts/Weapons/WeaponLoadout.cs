using System;
using UnityEngine;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// O set que o jogador vai levar para a próxima fase: no máximo uma arma de cada
    /// forma, escolhida entre as que ele já tem no <see cref="WeaponVault"/>.
    ///
    /// Cada forma tem TRÊS estados, e é a diferença entre os dois últimos que faz a
    /// mecânica de deixar espaço funcionar:
    ///   - nunca escolheu  -> leva a primeira que tiver dessa forma;
    ///   - escolheu uma    -> leva aquela;
    ///   - deixou de fora  -> entra na fase com o espaço VAZIO, de propósito, para
    ///                        encher com o que achar no chão durante o andar.
    ///
    /// Antes só existiam dois estados, e "deixou de fora" caía no mesmo valor de "nunca
    /// escolheu" — o espaço se enchia sozinho com a primeira arma do acervo e o jogador
    /// não tinha como ir com a mão livre.
    ///
    /// Toda leitura é validada contra o acervo: uma arma escolhida e depois perdida
    /// (morrer custa uma) simplesmente sai do set, em vez de virar um set inválido.
    /// </summary>
    public static class WeaponLoadout
    {
        private const string KeyPrefix = "ProceduralHappy.Loadout.";

        /// <summary>Nunca mexeu nesta forma. É o padrão do PlayerPrefs quando a chave não existe.</summary>
        private const int NeverChosen = -1;

        /// <summary>Escolheu conscientemente ir sem arma desta forma.</summary>
        private const int LeftBehind = -2;

        /// <summary>
        /// A arma que o jogador VAI levar desta forma, ou null se ele vai com o espaço
        /// vazio (de propósito, ou por não ter nenhuma arma dessa forma no acervo).
        /// É a única fonte de verdade do set: a HUD e o jogo leem daqui.
        /// </summary>
        public static WeaponDefinition ForBattle(WeaponKind kind)
        {
            WeaponVault.EnsureStartingKit();

            int stored = PlayerPrefs.GetInt(KeyFor(kind), NeverChosen);

            if (stored == LeftBehind)
            {
                return null; // espaço deixado aberto de propósito
            }

            if (stored >= 0 && stored < 3)
            {
                var variant = (WeaponVariant)stored;
                if (WeaponVault.Contains(kind, variant))
                {
                    return WeaponCatalog.Get(kind, variant);
                }
            }

            // nunca escolheu, ou a escolhida saiu do acervo: a primeira que tiver
            foreach (WeaponVariant variant in (WeaponVariant[])Enum.GetValues(typeof(WeaponVariant)))
            {
                if (WeaponVault.Contains(kind, variant))
                {
                    return WeaponCatalog.Get(kind, variant);
                }
            }

            return null; // não tem nenhuma arma desta forma
        }

        /// <summary>True se esta arma é exatamente a que vai ser levada.</summary>
        public static bool IsChosen(WeaponDefinition weapon)
        {
            if (weapon == null)
            {
                return false;
            }

            WeaponDefinition carried = ForBattle(weapon.Kind);
            return carried != null && carried.Variant == weapon.Variant;
        }

        /// <summary>True se o jogador vai entrar na fase sem arma desta forma.</summary>
        public static bool IsEmpty(WeaponKind kind) => ForBattle(kind) == null;

        /// <summary>Quantas armas o set tem de fato — os espaços vazios não contam.</summary>
        public static int CarriedCount()
        {
            int count = 0;

            foreach (WeaponKind kind in (WeaponKind[])Enum.GetValues(typeof(WeaponKind)))
            {
                if (ForBattle(kind) != null)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Clicar numa arma que você tem: se ela já era a levada, o espaço fica VAZIO
        /// (é assim que se abre lugar para o que achar na fase); senão, ela passa a ser a
        /// levada, substituindo a anterior daquela forma.
        ///
        /// Devolve false quando o pedido foi recusado, para a interface poder dizer por quê.
        /// </summary>
        public static bool Choose(WeaponDefinition weapon)
        {
            if (weapon == null || !WeaponVault.Contains(weapon))
            {
                return false; // não dá pra levar o que não se tem
            }

            if (!IsChosen(weapon))
            {
                Set(weapon.Kind, (int)weapon.Variant);
                return true;
            }

            // Esvaziar o último espaço deixaria o jogador entrar desarmado — e sem poder
            // atacar não há como matar nada nem encher o espaço de volta.
            if (CarriedCount() <= 1)
            {
                return false;
            }

            Set(weapon.Kind, LeftBehind);
            return true;
        }

        public static void Clear()
        {
            foreach (WeaponKind kind in (WeaponKind[])Enum.GetValues(typeof(WeaponKind)))
            {
                Set(kind, NeverChosen);
            }
        }

        private static void Set(WeaponKind kind, int value)
        {
            PlayerPrefs.SetInt(KeyFor(kind), value);
            PlayerPrefs.Save();
        }

        private static string KeyFor(WeaponKind kind) => KeyPrefix + (int)kind;
    }
}
