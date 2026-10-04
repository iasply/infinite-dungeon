using System;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.Gear;
using ProceduralHappy.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Painel de cheats do menu (Editor e Development Build). Duas seções, numa lista que
    /// rola: os interruptores (cada um liga/desliga só o seu) e os números da IA dos
    /// inimigos, ajustáveis com − e +. Montado em runtime como o resto da UI.
    /// </summary>
    public class CheatsPanel : MonoBehaviour
    {
        private const float RowHeight = 56f;
        private const float TuneRowHeight = 50f;
        private const float RowSpacing = 6f;
        private const float Padding = 20f;
        private const float HeaderHeight = 36f;
        private const float FooterHeight = 44f;
        private const float PanelHeight = 600f;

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
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, PanelHeight);
            panel.AddComponent<Image>().color = UITheme.Panel;

            float inner = width - Padding * 2f;

            AddLabel(panel.transform, "CHEATS", 24, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(Padding, -Padding), new Vector2(inner, HeaderHeight), TextAnchor.MiddleCenter);

            float listTop = Padding + HeaderHeight + 4f;
            float listHeight = PanelHeight - listTop - FooterHeight - Padding - 8f;
            Transform content = CreateScrollList(panel.transform, new Vector2(Padding, -listTop),
                new Vector2(inner, listHeight));

            foreach (Cheats.Entry entry in Cheats.All)
            {
                CreateToggleRow(content, entry, inner - 14f);
            }

            CreateSectionTitle(content, "IA DOS INIMIGOS", inner - 14f);

            foreach (Cheats.Tunable tunable in Cheats.AllTunables)
            {
                CreateTuneRow(content, tunable, inner - 14f);
            }

            float bottom = PanelHeight - Padding - FooterHeight;
            float half = (inner - 10f) / 2f;

            CreateButton(panel.transform, "Restaurar IA", new Vector2(Padding, -bottom),
                new Vector2(half, FooterHeight), new Color(0.45f, 0.3f, 0.3f), () =>
                {
                    Cheats.ResetTunables();
                    refreshAll?.Invoke();
                });

            CreateButton(panel.transform, "Fechar", new Vector2(Padding + half + 10f, -bottom),
                new Vector2(half, FooterHeight), UITheme.Accent, Hide);
        }

        /// <summary>Área rolável com layout vertical. Devolve o objeto onde as linhas entram.</summary>
        private Transform CreateScrollList(Transform parent, Vector2 topLeft, Vector2 size)
        {
            var scrollGo = new GameObject("List", typeof(RectTransform));
            scrollGo.transform.SetParent(parent, false);
            SetTopLeft(scrollGo.GetComponent<RectTransform>(), topLeft, size);

            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(scrollGo.transform, false);
            HudLayout.Stretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = RowSpacing;
            layout.padding = new RectOffset(0, 14, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            return content.transform;
        }

        private RectTransform CreateRow(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().preferredHeight = height;
            return go.GetComponent<RectTransform>();
        }

        private void CreateSectionTitle(Transform parent, string title, float width)
        {
            RectTransform row = CreateRow(parent, "Section", 36f);
            AddLabel(row, title, 18, FontStyle.Bold, UITheme.Warning, new Vector2(4f, -8f),
                new Vector2(width, 26f), TextAnchor.MiddleLeft);
        }

        private void CreateToggleRow(Transform parent, Cheats.Entry entry, float width)
        {
            RectTransform row = CreateRow(parent, $"Cheat_{entry.Name}", RowHeight);

            var image = row.gameObject.AddComponent<Image>();
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            AddLabel(row, entry.Name, 20, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(14f, -6f), new Vector2(width - 130f, 26f), TextAnchor.MiddleLeft);
            AddLabel(row, entry.Description, 14, FontStyle.Normal, UITheme.TextSecondary,
                new Vector2(14f, -30f), new Vector2(width - 130f, 20f), TextAnchor.MiddleLeft);

            Text stateText = AddRightLabel(row, 110f, 20, FontStyle.Bold);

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

        private void CreateTuneRow(Transform parent, Cheats.Tunable tunable, float width)
        {
            RectTransform row = CreateRow(parent, $"Tune_{tunable.Name}", TuneRowHeight);
            row.gameObject.AddComponent<Image>().color = UITheme.PanelAlt;

            const float buttonSize = 34f;
            const float valueWidth = 90f;
            float controls = buttonSize * 2f + valueWidth + 20f;

            AddLabel(row, tunable.Name, 18, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(14f, -5f), new Vector2(width - controls - 14f, 24f), TextAnchor.MiddleLeft);
            AddLabel(row, tunable.Description, 13, FontStyle.Normal, UITheme.TextSecondary,
                new Vector2(14f, -27f), new Vector2(width - controls - 14f, 20f), TextAnchor.MiddleLeft);

            // da direita para a esquerda: [+] valor [−]
            float x = width - 10f - buttonSize;
            Button plus = CreateButton(row, "+", new Vector2(x, -8f), new Vector2(buttonSize, buttonSize),
                UITheme.Accent, null);

            x -= valueWidth;
            Text value = AddLabel(row, string.Empty, 18, FontStyle.Bold, UITheme.TextPrimary,
                new Vector2(x, -8f), new Vector2(valueWidth, buttonSize), TextAnchor.MiddleCenter);

            x -= buttonSize;
            Button minus = CreateButton(row, "−", new Vector2(x, -8f), new Vector2(buttonSize, buttonSize),
                UITheme.Accent, null);

            void Refresh()
            {
                bool changed = !Mathf.Approximately(tunable.Value, tunable.Default);
                value.text = $"{tunable.Value:0.##} {tunable.Unit}".TrimEnd();
                value.color = changed ? UITheme.Warning : UITheme.TextPrimary;
            }

            minus.onClick.AddListener(() => { tunable.Nudge(-1); Refresh(); });
            plus.onClick.AddListener(() => { tunable.Nudge(1); Refresh(); });

            refreshAll += Refresh;
            Refresh();
        }

        private Button CreateButton(Transform parent, string label, Vector2 topLeft, Vector2 size, Color color,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Button_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetTopLeft(go.GetComponent<RectTransform>(), topLeft, size);

            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            HudLayout.ApplyButtonColors(button, color);

            Text text = AddLabel(go.transform, label, 22, FontStyle.Bold, Color.white, Vector2.zero, size,
                TextAnchor.MiddleCenter);
            HudLayout.Stretch(text.rectTransform);

            return button;
        }

        private Text AddRightLabel(Transform parent, float width, int fontSize, FontStyle style)
        {
            var go = new GameObject("State", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = Vector2.zero;

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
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
