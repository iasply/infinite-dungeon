using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Linha da HUD com a armadura vestida e o que ela faz. Fica logo abaixo das armas
    /// porque é o mesmo tipo de informação: o que está equipado agora.
    ///
    /// Mesmo arranjo da ResourceBar: só redesenha quando o <see cref="Armor"/> avisa que
    /// trocou. Não tem Update.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ArmorLabel : MonoBehaviour
    {
        private const float RowHeight = 26f;
        private const float SwatchSize = 16f;
        private const float Padding = 7f;

        /// <summary>Altura total do rótulo — usado por quem precisa empilhar algo abaixo dele.</summary>
        public const float Height = RowHeight * 1.6f;

        private Armor armor;
        private bool subscribed;

        private Image swatch;
        private Text title;
        private Text stats;

        public static ArmorLabel Create(Transform parent, Vector2 anchoredPosition, float width, Font font)
        {
            var go = new GameObject("ArmorLabel", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, Height);
            rect.anchoredPosition = anchoredPosition;

            var background = go.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.45f);
            background.raycastTarget = false;

            var label = go.AddComponent<ArmorLabel>();

            label.swatch = CreateSwatch(go.transform);
            float textLeft = Padding + SwatchSize + 8f;

            label.title = CreateText(go.transform, "Name", font, 14, FontStyle.Bold,
                textLeft, width - textLeft - Padding, -4f, 18f);
            label.stats = CreateText(go.transform, "Stats", font, 12, FontStyle.Normal,
                textLeft, width - textLeft - Padding, -21f, 16f);

            return label;
        }

        public void Bind(Armor wornArmor)
        {
            Unsubscribe();
            armor = wornArmor;
            Subscribe();
            Redraw();
        }

        private void OnEnable()
        {
            Subscribe();
            Redraw();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnArmorChanged(ArmorDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            swatch.sprite = CombatSprites.Ring;
            swatch.color = definition.Tint;
            title.text = definition.DisplayName;
            title.color = definition.Tint;

            stats.text = $"-{definition.DamageReduction * 100f:0}% dano   ·   " +
                         $"{definition.MoveSpeedMultiplier:0.00}x vel   ·   " +
                         $"{definition.StaminaRegenMultiplier:0.00}x fôlego";
            stats.color = new Color(1f, 1f, 1f, 0.6f);
        }

        private void Redraw()
        {
            if (armor != null)
            {
                OnArmorChanged(armor.Current);
            }
        }

        private void Subscribe()
        {
            if (subscribed || armor == null || !isActiveAndEnabled)
            {
                return;
            }

            armor.Changed += OnArmorChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            armor.Changed -= OnArmorChanged;
            subscribed = false;
        }

        private static Image CreateSwatch(Transform parent)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(SwatchSize, SwatchSize);
            rect.anchoredPosition = new Vector2(Padding, 0f);

            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, Font font, int fontSize,
            FontStyle style, float x, float width, float y, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }
    }
}
