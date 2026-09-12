using System;
using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A armadura que este personagem está vestindo. Jogador e inimigo usam o mesmo
    /// componente com as mesmas definições.
    ///
    /// Quem consome (Health, Stamina, movimento) lê as propriedades daqui na hora que
    /// precisa, em vez de guardar uma cópia: trocar de armadura no meio da fase passa a
    /// valer no mesmo instante, sem ninguém precisar ser avisado. O evento existe só para
    /// a HUD, que precisa redesenhar.
    /// </summary>
    public class Armor : MonoBehaviour
    {
        private ArmorDefinition current;

        public ArmorDefinition Current => current ??= ArmorCatalog.Get(ArmorCatalog.Starting);

        public event Action<ArmorDefinition> Changed;

        public float MoveSpeedMultiplier => Current.MoveSpeedMultiplier;
        public float StaminaRegenMultiplier => Current.StaminaRegenMultiplier;

        /// <summary>O que sobra de um golpe depois de passar por esta armadura.</summary>
        public float Mitigate(float damage) => Current.Mitigate(damage);

        public void Equip(ArmorDefinition armor)
        {
            if (armor == null || armor == current)
            {
                return;
            }

            current = armor;
            Changed?.Invoke(current);
        }

        /// <summary>Veste <paramref name="incoming"/> e devolve a que estava no corpo.</summary>
        public ArmorDefinition Swap(ArmorDefinition incoming)
        {
            ArmorDefinition outgoing = Current;
            Equip(incoming);
            return outgoing;
        }
    }
}
