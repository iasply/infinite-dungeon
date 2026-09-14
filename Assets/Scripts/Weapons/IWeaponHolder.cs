using System;
using System.Collections.Generic;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// Quem empunha armas e avisa quando troca. A HUD escuta esta interface e não conhece
    /// o PlayerCombat — mesmo arranjo do IResource usado pelas barras.
    /// </summary>
    public interface IWeaponHolder
    {
        /// <summary>A arma equipada agora. Null quando o espaço selecionado está vazio.</summary>
        WeaponDefinition CurrentWeapon { get; }

        /// <summary>
        /// Qual espaço está selecionado. Vem separado da arma porque um espaço vazio
        /// continua sendo o selecionado — comparar por arma não distinguiria dois vazios.
        /// </summary>
        WeaponKind CurrentKind { get; }

        /// <summary>Tudo que está carregando, uma arma por forma, na ordem do WeaponKind.</summary>
        IReadOnlyList<WeaponDefinition> Loadout { get; }

        /// <summary>
        /// Dispara ao trocar de arma equipada E ao trocar uma arma do inventário por uma
        /// do chão — os dois casos mudam o que a HUD precisa mostrar.
        /// </summary>
        event Action<WeaponDefinition> WeaponChanged;
    }
}
