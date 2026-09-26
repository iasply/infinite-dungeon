using System;
using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Baú do tesouro. Abre com E, como tudo mais no jogo, e larga o prêmio no chão ao
    /// lado em vez de entregá-lo direto — assim o prêmio passa pela mesma ficha de troca
    /// das outras armas e armaduras, e o jogador continua decidindo se quer.
    ///
    /// Onde ele pode nascer é decidido no <see cref="ProceduralHappy.Level.LevelAssembler"/>,
    /// que valida as duas coisas: a célula tem que ser CHÃO e tem que ser alcançável a pé a
    /// partir das portas da sala. Um baú atrás de uma parede seria uma provocação.
    /// </summary>
    public class TreasureChest : PickupDrop
    {
        private const float Size = 0.62f;

        private static readonly Color Wood = new Color(0.55f, 0.35f, 0.16f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.28f);

        /// <summary>Disparado ao abrir. Quem criou o baú é que solta o prêmio e o destrói.</summary>
        public event Action<TreasureChest> Opened;

        public static TreasureChest Spawn(Transform parent, Vector3 localPosition)
        {
            var go = new GameObject("TreasureChest");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            CreatePart(go.transform, "Body", new Vector3(Size, Size * 0.78f, 1f), 4, Wood);
            CreatePart(go.transform, "Lid", new Vector3(Size, Size * 0.26f, 1f), 5, Gold,
                new Vector3(0f, Size * 0.3f, 0f));
            CreatePart(go.transform, "Lock", new Vector3(Size * 0.16f, Size * 0.2f, 1f), 6, Gold);

            var chest = go.AddComponent<TreasureChest>();
            chest.InitializeDrop();

            return chest;
        }

        public override InteractionOffer Describe(IEquipmentHolder holder) => new InteractionOffer(
            "Baú do tesouro",
            Gold,
            "alguma coisa útil lá dentro",
            "[E]  abrir",
            CombatSprites.Square);

        public override void Use(IEquipmentHolder holder)
        {
            Impact.Play(transform.position, null, Gold, 0f);
            Opened?.Invoke(this);
        }

        private static void CreatePart(Transform parent, string name, Vector3 scale, int order,
            Color color, Vector3 offset = default)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.transform.localScale = scale;

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.color = color;
            renderer.sortingOrder = order;
        }
    }
}
