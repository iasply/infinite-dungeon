using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// O que o jogador tem equipado, visto por quem está no chão. É o contrato mínimo
    /// para um item conseguir se trocar sozinho, sem conhecer o PlayerCombat nem o Armor.
    /// Quem não mexe em equipamento (a saída da fase, por exemplo) simplesmente ignora.
    /// </summary>
    public interface IEquipmentHolder
    {
        /// <summary>
        /// Quem está interagindo. Existe porque nem todo interagível mexe em equipamento:
        /// uma poção precisa chegar na vida, e sem isto ela teria que conhecer o jogador.
        /// </summary>
        GameObject Owner { get; }

        WeaponDefinition WeaponOfKind(WeaponKind kind);

        /// <summary>Equipa a arma e devolve a que saiu da mão.</summary>
        WeaponDefinition SwapWeapon(WeaponDefinition incoming);

        ArmorDefinition WornArmor { get; }

        /// <summary>Veste a armadura e devolve a que saiu do corpo.</summary>
        ArmorDefinition SwapArmor(ArmorDefinition incoming);
    }

    /// <summary>
    /// Estratégia do que se faz com E — mesmo padrão das estratégias de ataque do inimigo:
    /// cada coisa sabe se descrever e o que fazer, e quem aperta a tecla não precisa saber
    /// o que ela é.
    ///
    /// É isso que mantém o <see cref="ProceduralHappy.Player.Interactor"/> sem um "se for
    /// arma faça X, se for armadura faça Y, se for portal faça Z" — e foi o que permitiu a
    /// saída da fase reaproveitar a mesma ficha de HUD das armas, sem código novo nela.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Como isto se apresenta na ficha da HUD, já comparado com o equipado.</summary>
        InteractionOffer Describe(IEquipmentHolder holder);

        /// <summary>O que acontece quando o jogador aperta E aqui.</summary>
        void Use(IEquipmentHolder holder);

        /// <summary>
        /// A segunda ação (tecla F): guardar no inventário em vez de equipar. A maioria das
        /// coisas não tem, então o padrão é não fazer nada.
        /// </summary>
        void UseAlternate(IEquipmentHolder holder) { }
    }
}
