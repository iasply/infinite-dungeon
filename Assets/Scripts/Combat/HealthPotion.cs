using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Poção de vida no chão. É o primeiro jeito de recuperar vida no jogo: até aqui a
    /// barra só descia, e uma fase era uma corrida contra um recurso que nunca voltava.
    ///
    /// Cura uma FRAÇÃO da vida máxima, não um valor fixo: um número fixo significaria
    /// coisas muito diferentes para quem está com a barra cheia e para quem está no fim.
    /// </summary>
    public class HealthPotion : PickupDrop
    {
        private const float Size = 0.36f;
        private const float HealFraction = 0.4f;

        private static readonly Color Liquid = new Color(0.95f, 0.3f, 0.42f);

        /// <summary>Disparado quando alguém bebe — quem criou a poção é que a destrói.</summary>
        public event System.Action<HealthPotion> Consumed;

        public static HealthPotion Spawn(Transform parent, Vector3 localPosition)
        {
            var go = new GameObject("HealthPotion");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            WeaponDrop.CreateBacking(go.transform, Size * 1.5f);

            // Um losango claro com um miolo vermelho: de longe não se confunde nem com o
            // losango cheio das armas nem com a moldura vazada das armaduras.
            CreatePart(go.transform, "Glass", Size, 4, new Color(0.9f, 0.93f, 0.96f), 45f);
            CreatePart(go.transform, "Liquid", Size * 0.52f, 5, Liquid, 45f);

            var potion = go.AddComponent<HealthPotion>();
            potion.InitializeDrop();

            return potion;
        }

        public override InteractionOffer Describe(IEquipmentHolder holder)
        {
            var health = holder.Owner != null ? holder.Owner.GetComponent<Health>() : null;
            float amount = health != null ? health.Max * HealFraction : 0f;

            string details = health != null
                ? $"recupera {amount:0} de vida   ·   você tem {health.Current:0} de {health.Max:0}"
                : $"recupera {HealFraction * 100f:0}% da vida";

            return new InteractionOffer("Poção de vida", Liquid, details, "[E]  beber", CombatSprites.Circle);
        }

        public override void Use(IEquipmentHolder holder)
        {
            var health = holder.Owner != null ? holder.Owner.GetComponent<Health>() : null;
            if (health == null)
            {
                return;
            }

            health.Heal(health.Max * HealFraction);
            Impact.Play(transform.position, holder.Owner, Liquid, 0f);

            Consumed?.Invoke(this);
        }

        private static void CreatePart(Transform parent, string name, float size, int order,
            Color color, float rotation)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.color = color;
            renderer.sortingOrder = order;
        }
    }
}
