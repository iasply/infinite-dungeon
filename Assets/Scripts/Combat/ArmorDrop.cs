using System;
using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A armadura de um inimigo morto, caída no chão. Desenhada como um quadrado vazado
    /// (moldura), e não um losango cheio como as armas — dá pra saber o que é de longe,
    /// antes de chegar perto e ler a ficha.
    /// </summary>
    public class ArmorDrop : PickupDrop
    {
        private const float Size = 0.44f;

        private SpriteRenderer frame;

        public ArmorDefinition Armor { get; private set; }

        /// <summary>Disparado quando a armadura guardada muda (o jogador trocou pela dele).</summary>
        public event Action<ArmorDrop> ArmorSwapped;

        public static ArmorDrop Spawn(Transform parent, Vector3 localPosition, ArmorDefinition armor)
        {
            var go = new GameObject($"ArmorDrop_{armor.Class}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            WeaponDrop.CreateBacking(go.transform, Size * 1.45f);

            SpriteRenderer frame = CreateSquare(go.transform, "Frame", Size, 4);

            // o miolo escuro é o que transforma o quadrado cheio numa moldura
            SpriteRenderer hole = CreateSquare(go.transform, "Hole", Size * 0.5f, 5);
            hole.color = new Color(0.05f, 0.05f, 0.07f);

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
            string action = worn != null ? $"[E]  vestir no lugar da {worn.DisplayName}" : "[E]  vestir";

            return new InteractionOffer(Armor.DisplayName, Armor.Tint, stats, action);
        }

        public override void Use(IEquipmentHolder holder)
        {
            SetArmor(holder.SwapArmor(Armor));
            ArmorSwapped?.Invoke(this);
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

        private static SpriteRenderer CreateSquare(Transform parent, string name, float size, int sortingOrder)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.sortingOrder = sortingOrder;

            return renderer;
        }
    }
}
