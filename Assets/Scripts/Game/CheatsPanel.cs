using System;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.Gear;
using ProceduralHappy.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Painel de cheats do menu (Editor e Development Build): uma linha por cheat, cada
    /// uma liga/desliga só o seu. Montado em runtime como o resto da UI.
    /// </summary>
    public class CheatsPanel : MonoBehaviour
    {
        private const float RowHeight = 56f;
        private const float RowSpacing = 8f;
        private const float Padding = 20f;
        private const float HeaderHeight = 36f;
        private const float FooterHeight = 44f;

        private GameObject overlay;
        private Font font;
        private Action refreshAll;

        public static CheatsPanel Create(Transform parent, float width, Font font)
        {
            var root = new GameObject("CheatsPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            HudLayout.Stretch(root.GetComponent<RectTransform>());

            var panel = root.AddComponent<CheatsPanel>();
            panel.font = font;

            var overlay = new GameObject("Overlay", typeof(RectTransform));
            overlay.transform.SetParent(root.transform, false);
            HudLayout.Stretch(overlay.GetComponent<RectTransform>());
            overlay.AddComponent<Image>().color = UITheme.Overlay;

            panel.overlay = overlay;
            panel.Build(overlay.transform, width);
            overlay.SetActive(false);

            return panel;
        }

        public void Show()
        {
            refreshAll?.Invoke();
            overlay.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => overlay.SetActive(false);

        private void Build(Transform parent, float width)
        {
            int count = Cheats.All.Length;
            float height = Padding * 2f + HeaderHeight + count * RowHeight + (count - 1) * RowSpacing
                           + 12f + FooterHeight;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            panel.AddComponent<Image>().color = UITheme.Panel;

            float y = -Padding;
            AddLabel(panel.transform, "CHEATS", 24, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(Padding, y), new Vector2(width - Padding * 2f, HeaderHeight), TextAnchor.MiddleCenter);
            y -= HeaderHeight;

            foreach (Cheats.Entry entry in Cheats.All)
            {
                CreateRow(panel.transform, entry, new Vector2(Padding, y), new Vector2(width - Padding * 2f, RowHeight));
                y -= RowHeight + RowSpacing;
            }

            y -= 12f - RowSpacing;
            CreateButton(panel.transform, "Fechar", new Vector2(Padding, y),
                new Vector2(width - Padding * 2f, FooterHeight), UITheme.Accent, Hide);
        }

        private void CreateRow(Transform parent, Cheats.Entry entry, Vector2 topLeft, Vector2 size)
        {
            var go = new GameObject($"Cheat_{entry.Name}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetTopLeft(go.GetComponent<RectTransform>(), topLeft, size);

            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            Text title = AddLabel(go.transform, entry.Name, 20, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(14f, -6f), new Vector2(size.x - 130f, 26f), TextAnchor.MiddleLeft);
            AddLabel(go.transform, entry.Description, 14, FontStyle.Normal, UITheme.TextSecondary,
                new Vector2(14f, -30f), new Vector2(size.x - 130f, 20f), TextAnchor.MiddleLeft);

            var state = new GameObject("State", typeof(RectTransform));
            state.transform.SetParent(go.transform, false);
            var stateRect = state.GetComponent<RectTransform>();
            stateRect.anchorMin = new Vector2(1f, 0f);
            stateRect.anchorMax = new Vector2(1f, 1f);
            stateRect.pivot = new Vector2(1f, 0.5f);
            stateRect.sizeDelta = new Vector2(110f, 0f);
            stateRect.anchoredPosition = Vector2.zero;
            Text stateText = state.AddComponent<Text>();
            stateText.font = font;
            stateText.fontSize = 20;
            stateText.fontStyle = FontStyle.Bold;
            stateText.alignment = TextAnchor.MiddleCenter;
            stateText.raycastTarget = false;

            void Refresh()
            {
                bool on = entry.Get();
                stateText.text = on ? "LIGADO" : "DESLIGADO";
                stateText.color = on ? UITheme.Success : UITheme.TextDisabled;
                image.color = on ? new Color(0.2f, 0.45f, 0.25f, 0.9f) : UITheme.PanelAlt;
                HudLayout.ApplyButtonColors(button, image.color);
            }

            button.onClick.AddListener(() =>
            {
                entry.Set(!entry.Get());
                // ligar "Tudo desbloqueado" já libera o acervo; desligar mantém o que está guardado
                WeaponVault.EnsureStartingKit();
                ArmorVault.EnsureStartingKit();
                Refresh();
            });

            refreshAll += Refresh;
            Refresh();
        }

        private void CreateButton(Transform parent, string label, Vector2 topLeft, Vector2 size, Color color,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Button_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetTopLeft(go.GetComponent<RectTransform>(), topLeft, size);

            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            HudLayout.ApplyButtonColors(button, color);

            Text text = AddLabel(go.transform, label, 22, FontStyle.Bold, Color.white, Vector2.zero, size,
                TextAnchor.MiddleCenter);
            HudLayout.Stretch(text.rectTransform);
        }

        private Text AddLabel(Transform parent, string content, int fontSize, FontStyle style, Color color,
            Vector2 topLeft, Vector2 size, TextAnchor alignment)
        {
            var go = new GameObject($"Label_{content}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetTopLeft(go.GetComponent<RectTransform>(), topLeft, size);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static void SetTopLeft(RectTransform rect, Vector2 topLeft, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = topLeft;
        }
    }
}
