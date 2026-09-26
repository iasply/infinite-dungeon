using UnityEngine;
using ProceduralHappy.Combat;

namespace ProceduralHappy.Weapons
{
    /// <summary>
    /// Uma forma por tipo de arma, pra dar identidade visual sem depender de arte externa:
    /// losango = espada, triângulo = arco, hexágono = martelo. Fonte única usada tanto pelo
    /// corpo do inimigo que a carrega quanto por todo ícone/swatch de UI que hoje é só um
    /// quadrado de cor lisa (drops, barras de arma, ficha de item, arsenal).
    /// </summary>
    public static class WeaponIconSprite
    {
        /// <summary>Versão sombreada, pra corpos de personagem (maiores, no mundo).</summary>
        public static Sprite Shaded(WeaponKind kind) => kind switch
        {
            WeaponKind.Bow => CombatSprites.ShadedTriangle,
            WeaponKind.Hammer => CombatSprites.ShadedHexagon,
            _ => CombatSprites.ShadedDiamond
        };

        /// <summary>Versão lisa, pra ícones pequenos de UI onde o gradiente não se percebe.</summary>
        public static Sprite Flat(WeaponKind kind) => kind switch
        {
            WeaponKind.Bow => CombatSprites.Triangle,
            WeaponKind.Hammer => CombatSprites.Hexagon,
            _ => CombatSprites.Diamond
        };
    }
}
