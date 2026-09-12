using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.UI;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Ficha do item que está no chão ao alcance: o que ele é, quanto ele rende, e o que
    /// você daria em troca. Aparece sozinha ao chegar perto e some ao sair.
    ///
    /// O quadrado colorido à esquerda é o lugar da arte do item. Enquanto ela não existe,
    /// ele mostra a cor da arma — que é a mesma que o inimigo vestia e a mesma do flash do
    /// golpe, então já funciona como identificação.
    ///
    /// Mesmo arranjo da ResourceBar e do WeaponLabel: só redesenha quando o
    /// <see cref="IInteractionProbe"/> avisa. Não tem Update.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class InteractionPrompt : MonoBehaviour
    {
        private const float SwatchSize = 46f;
        private const float Padding = 10f;

        private IInteractionProbe probe;
        private bool subscribed;

        private GameObject panel;
        private Image swatch;
        private Text title;
        private Text stats;
        private Text hint;

        public static InteractionPrompt Create(Transform parent, Vector2 size, float bottomMargin, Font font)
        {
            // A raiz fica SEMPRE ativa e só carrega o componente; quem some é o painel
            // filho. Esconder a raiz desativaria o próprio InteractionPrompt, que aí nunca mais
            // receberia o evento pra voltar a aparecer.
            var root = new GameObject("InteractionPrompt", typeof(RectTransform));
            root.transform.SetParent(parent, false);

            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.sizeDelta = size;
            rootRect.anchoredPosition = new Vector2(0f, bottomMargin);

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            HudLayout.Stretch(panel.GetComponent<RectTransform>());

            var background = panel.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.72f);
            background.raycastTarget = false;

            var prompt = root.AddComponent<InteractionPrompt>();
            prompt.panel = panel;
            prompt.Build(panel.transform, size, font);
            prompt.Hide();

            return prompt;
        }

        public void Bind(IInteractionProbe pickupProbe)
        {
            Unsubscribe();
            probe = pickupProbe;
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

        private void Build(Transform parent, Vector2 size, Font font)
        {
            float textLeft = Padding * 2f + SwatchSize;
            float textWidth = size.x - textLeft - Padding;

            swatch = CreateSwatch(parent);
            title = CreateText(parent, "Title", font, 19, FontStyle.Bold, textLeft, textWidth, -Padding, 24f);
            stats = CreateText(parent, "Stats", font, 15, FontStyle.Normal, textLeft, textWidth, -Padding - 24f, 20f);
            hint = CreateText(parent, "Hint", font, 15, FontStyle.Italic, textLeft, textWidth, -Padding - 44f, 20f);
        }

        private static Image CreateSwatch(Transform parent)
        {
            // moldura clara + preenchimento colorido: o preenchimento é o que vira a arte
            // do item quando ela existir, e a moldura faz ele se destacar do painel preto.
            var frame = new GameObject("ItemIcon", typeof(RectTransform));
            frame.transform.SetParent(parent, false);

            var frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0f, 1f);
            frameRect.anchorMax = new Vector2(0f, 1f);
            frameRect.pivot = new Vector2(0f, 1f);
            frameRect.sizeDelta = new Vector2(SwatchSize, SwatchSize);
            frameRect.anchoredPosition = new Vector2(Padding, -Padding);

            var frameImage = frame.AddComponent<Image>();
            frameImage.color = new Color(1f, 1f, 1f, 0.28f);
            frameImage.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(frame.transform, false);

            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);

            var fillImage = fill.AddComponent<Image>();
            fillImage.raycastTarget = false;

            return fillImage;
        }

        private static Text CreateText(Transform parent, string name, Font font, int fontSize,
            FontStyle style, float left, float width, float top, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left, top);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        private void OnOfferChanged(InteractionOffer? offer)
        {
            if (!offer.HasValue)
            {
                Hide();
                return;
            }

            InteractionOffer target = offer.Value;

            swatch.color = target.Tint;
            title.text = target.Name;
            title.color = target.Tint;
            stats.text = target.Details;
            hint.text = target.Action;

            panel.SetActive(true);
        }

        private void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void Redraw()
        {
            if (ProbeAlive())
            {
                OnOfferChanged(probe.CurrentOffer);
            }
        }

        private void Subscribe()
        {
            if (subscribed || !ProbeAlive() || !isActiveAndEnabled)
            {
                return;
            }

            probe.OfferChanged += OnOfferChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            probe.OfferChanged -= OnOfferChanged;
            subscribed = false;
        }

        // Mesmo cuidado da ResourceBar: o dono é um MonoBehaviour, então depois de
        // destruído a referência C# continua válida mas o objeto Unity não.
        private bool ProbeAlive() =>
            probe != null && (probe is not Object unityObject || unityObject != null);
    }
}
