using System;
using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A armadura de um inimigo morto, caída no chão. Desenhada como um anel — a mesma
    /// moldura do contorno de armadura no corpo do inimigo — e não uma forma cheia como as
    /// armas: dá pra saber o que é de longe, antes de chegar perto e ler a ficha.
    /// </summary>
    public class ArmorDrop : PickupDrop
    {
        private const float Size = 0.5f;

        private SpriteRenderer frame;

        public ArmorDefinition Armor { get; private set; }

        /// <summary>Disparado quando a armadura guardada muda (o jogador trocou pela dele).</summary>
        public event Action<ArmorDrop> ArmorSwapped;

        /// <summary>Disparado quando a armadura sai do chão para o inventário, sem deixar nada no lugar.</summary>
        public event Action<ArmorDrop> Taken;

        public static ArmorDrop Spawn(Transform parent, Vector3 localPosition, ArmorDefinition armor)
        {
            var go = new GameObject($"ArmorDrop_{armor.Class}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            WeaponDrop.CreateBacking(go.transform, Size * 1.3f);

            var frameObject = new GameObject("Frame", typeof(SpriteRenderer));
            frameObject.transform.SetParent(go.transform, false);
            frameObject.transform.localScale = Vector3.one * Size;

            SpriteRenderer frame = frameObject.GetComponent<SpriteRenderer>();
            frame.sprite = CombatSprites.Ring;
            frame.sortingOrder = 4;

            var drop = go.AddComponent<ArmorDrop>();
            drop.frame = frame;
            drop.SetArmor(armor);
            drop.InitializeDrop();

            return drop;
        }

        public override InteractionOffer Describe(IEquipmentHolder holder)
        {
            string stats = $"apara {Armor.DamageReduction * 100f:0}%   ·   " +
                           $"velocidade {Armor.MoveSpeedMultiplier:0.00}x   ·   " +
                           $"fôlego {Armor.StaminaRegenMultiplier:0.00}x";

            ArmorDefinition worn = holder.WornArmor;
            string action = (worn != null ? $"[E]  vestir no lugar da {worn.DisplayName}" : "[E]  vestir")
                            + "   ·   [F]  guardar no inventário";

            return new InteractionOffer(Armor.DisplayName, Armor.Tint, stats, action, CombatSprites.Ring);
        }

        public override void Use(IEquipmentHolder holder)
        {
            SetArmor(holder.SwapArmor(Armor));
            ArmorSwapped?.Invoke(this);
        }

        /// <summary>Guarda a armadura direto no acervo, sem vestir. Fica a salvo da perda por morte.</summary>
        public override void UseAlternate(IEquipmentHolder holder)
        {
            ArmorVault.Store(Armor);
            Taken?.Invoke(this);
        }

        private void SetArmor(ArmorDefinition armor)
        {
            Armor = armor;
            name = $"ArmorDrop_{armor.Class}";

            if (frame != null)
            {
                frame.color = armor.Tint;
            }
        }

    }
}
