using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Uma arma largada no chão de uma sala. Guardada como forma + variação (e não como
    /// WeaponDefinition) porque é o par que identifica a arma no catálogo: assim a sala
    /// pode ser reconstruída do zero e o drop volta idêntico.
    /// </summary>
    public struct DroppedWeapon
    {
        public Vector2Int Cell;
        public WeaponKind Kind;
        public WeaponVariant Variant;
    }

    /// <summary>Uma armadura largada no chão de uma sala. Mesma ideia do DroppedWeapon.</summary>
    public struct DroppedArmor
    {
        public Vector2Int Cell;
        public ArmorClass Class;
    }

    /// <summary>
    /// Uma sala já posicionada na fase: qual preset foi usado e a matriz final de tiles
    /// (cópia do preset com as portas já abertas nas direções conectadas). Não sabe nada
    /// sobre o grid macro da fase (isso é o domínio Floor) além da própria posição nele.
    /// </summary>
    public class RoomInstance
    {
        public Vector2Int GridPosition;
        public bool IsStartRoom;
        public bool IsLastRoom;
        public RoomPreset Preset;
        public int[] Tiles;

        /// <summary>True quando todos os inimigos originais da sala já foram mortos. Uma
        /// vez limpa, a sala nunca mais gera inimigos ao ser reconstruída (reentrada).</summary>
        public bool Cleared;

        /// <summary>
        /// Onde o baú desta sala está, se ela tem um. Validado na montagem: chão, e
        /// alcançável a pé a partir das portas.
        /// </summary>
        public Vector2Int? ChestCell;

        /// <summary>Uma vez aberto, o baú não volta ao reentrar na sala.</summary>
        public bool ChestOpened;

        /// <summary>Armas largadas aqui. Sobrevivem a sair e voltar na sala.</summary>
        public List<DroppedWeapon> DroppedWeapons = new List<DroppedWeapon>();

        /// <summary>Armaduras largadas aqui. Mesma regra.</summary>
        public List<DroppedArmor> DroppedArmors = new List<DroppedArmor>();

        /// <summary>
        /// Onde a saída do andar se abriu, se já se abriu. Guardado (e não só criado na
        /// hora) para o portal reaparecer no mesmo lugar se o jogador sair e voltar nesta
        /// sala antes de decidir ir embora.
        /// </summary>
        public Vector2Int? ExitCell;

        public int GetTile(int x, int y) => Tiles[y * RoomPreset.Width + x];
    }
}
