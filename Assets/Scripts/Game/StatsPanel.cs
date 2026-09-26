using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.UI;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Painel de estatísticas: quantas partidas, vitórias, mortes, salas limpas, inimigos
    /// e chefes derrotados ao longo de TODA a jogatina — não só a última partida, isso já
    /// tem lugar próprio no resultado do menu. Mesmo esquema visual do <see cref="ArsenalPanel"/>
    /// (véu, painel arredondado, abertura animada), só que sem interação: aqui não se
    /// escolhe nada, só se lê.
    /// </summary>
    public class StatsPanel : MonoBehaviour
    {
        private const float RowHeight = 34f;
        private const float RowSpacing = 4f;
        private const float Padding = 18f;
        private const float HeaderHeight = 34f;
        private const float FooterHeight = 42f;
        private const float AnimateSeconds = 0.14f;
        private const float OpenScale = 0.92f;

        private sealed class Row
        {
            public Func<int> Value;
            public Text Label;
            public Text Number;
        }

        private readonly List<Row> rows = new List<Row>();

        private GameObject overlay;
        private CanvasGroup overlayGroup;
        private RectTransform panelRect;
        private Font font;
        private bool everShown;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public static StatsPanel Create(Transform parent, float width, Font font, Color buttonColor)
        {
            var root = new GameObject("StatsPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            HudLayout.Stretch(root.GetComponent<RectTransform>());

            var stats = root.AddComponent<StatsPanel>();
            stats.font = font;

            var overlay = new GameObject("Overlay", typeof(RectTransform));
            overlay.transform.SetParent(root.transform, false);
            HudLayout.Stretch(overlay.GetComponent<RectTransform>());
            overlay.AddComponent<Image>().color = UITheme.Overlay;
            stats.overlayGroup = overlay.AddComponent<CanvasGroup>();

            stats.overlay = overlay;
            stats.Build(overlay.transform, width, buttonColor);
            stats.Hide();

            return stats;
        }

        public void Show()
        {
            Refresh();
            overlay.SetActive(true);
            transform.SetAsLastSibling();
            everShown = true;

            StopAllCoroutines();
            StartCoroutine(Animate(opening: true));
        }

        public void Hide()
        {
            if (!everShown)
            {
                overlay.SetActive(false);
                return;
            }

            StopAllCoroutines();
            StartCoroutine(Animate(opening: false));
        }

        private IEnumerator Animate(bool opening)
        {
            float elapsed = 0f;

            while (elapsed < AnimateSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / AnimateSeconds);
                float eased = opening ? 1f - (1f - t) * (1f - t) : t * t;
                float progress = opening ? eased : 1f - eased;

                overlayGroup.alpha = progress;
                panelRect.localScale = Vector3.one * Mathf.Lerp(OpenScale, 1f, progress);

                yield return null;
            }

            overlayGroup.alpha = opening ? 1f : 0f;
            panelRect.localScale = Vector3.one * (opening ? 1f : OpenScale);

            if (!opening)
            {
                overlay.SetActive(false);
            }
        }

        private void Build(Transform parent, float width, Color buttonColor)
        {
            int rowCount = 6;
            float height = Padding * 2f + HeaderHeight
                           + rowCount * RowHeight + (rowCount - 1) * RowSpacing
                           + 12f + FooterHeight;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);

            panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(width, height);
            panelRect.anchoredPosition = Vector2.zero;

            var panelImage = panel.AddComponent<Image>();
            panelImage.sprite = HudLayout.RoundedRect;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = UITheme.Panel;

            CreateText(panel.transform, "Header", "ESTATÍSTICAS", 24, FontStyle.Bold,
                TextAnchor.MiddleCenter, Padding, width - Padding * 2f, -Padding, HeaderHeight, UITheme.TextPrimary);

            float rowsTop = -(Padding + HeaderHeight);

            AddRow(panel.transform, 0, rowsTop, width, "Partidas jogadas", () => GameStats.GamesPlayed);
            AddRow(panel.transform, 1, rowsTop, width, "Vitórias", () => GameStats.Victories);
            AddRow(panel.transform, 2, rowsTop, width, "Mortes", () => GameStats.Deaths);
            AddRow(panel.transform, 3, rowsTop, width, "Salas limpas", () => GameStats.RoomsCleared);
            AddRow(panel.transform, 4, rowsTop, width, "Inimigos derrotados", () => GameStats.EnemiesKilled);
            AddRow(panel.transform, 5, rowsTop, width, "Chefes derrotados", () => GameStats.BossesDefeated);

            CreateFooterButton(panel.transform, width, buttonColor);
        }

        private void AddRow(Transform parent, int index, float top, float width, string label, Func<int> value)
        {
            float y = top - index * (RowHeight + RowSpacing);

            var go = new GameObject($"Row_{index}", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width - Padding * 2f, RowHeight);
            rect.anchoredPosition = new Vector2(Padding, y);

            go.AddComponent<Image>().color = UITheme.PanelAlt;

            Text labelText = CreateText(go.transform, "Label", label, 16, FontStyle.Normal,
                TextAnchor.MiddleLeft, 12f, rect.sizeDelta.x - 100f, 0f, RowHeight, UITheme.TextSecondary);

            Text numberText = CreateText(go.transform, "Value", "0", 18, FontStyle.Bold,
                TextAnchor.MiddleRight, rect.sizeDelta.x - 92f, 80f, 0f, RowHeight, UITheme.Accent);

            rows.Add(new Row { Value = value, Label = labelText, Number = numberText });
        }

        private void CreateFooterButton(Transform parent, float width, Color color)
        {
            var go = new GameObject("Button_Close", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(width - Padding * 4f, FooterHeight);
            rect.anchoredPosition = new Vector2(0f, Padding);

            var image = go.AddComponent<Image>();
            image.sprite = HudLayout.RoundedRect;
            image.type = Image.Type.Sliced;
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Hide);
            HudLayout.ApplyButtonColors(button, color);

            Text label = CreateText(go.transform, "Label", "Fechar", 18, FontStyle.Bold,
                TextAnchor.MiddleCenter, 0f, rect.sizeDelta.x, 0f, FooterHeight, UITheme.TextPrimary);
            HudLayout.Stretch(label.rectTransform);
        }

        private void Refresh()
        {
            foreach (Row row in rows)
            {
                row.Number.text = row.Value().ToString();
            }
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style,
            TextAnchor alignment, float x, float width, float y, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            // Ancorado no topo do pai (painel ou linha) — o TextAnchor abaixo é quem
            // centraliza o texto DENTRO desta caixa, então o resultado é o mesmo texto
            // vertical-centralizado numa linha inteira ou um cabeçalho colado no topo do
            // painel, dependendo só de onde a caixa é posicionada.
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;

            return text;
        }
    }
}
