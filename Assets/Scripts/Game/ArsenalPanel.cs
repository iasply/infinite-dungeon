using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;
using ProceduralHappy.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Tela do arsenal: as 9 armas numa coluna, as 3 armaduras na outra. O que ainda não
    /// foi trazido de uma fase aparece apagado — mostrar o que falta (e não só o que se
    /// tem) é o que transforma a lista numa coleção.
    ///
    /// Também é onde o set é montado: clicar no que você tem escolhe para a próxima fase.
    /// Uma arma de cada forma e uma armadura, então escolher outra do mesmo tipo
    /// substitui. É daqui que sai o equipamento da partida — nada é sorteado.
    ///
    /// Duas colunas e altura calculada do conteúdo, e não números fixos: com a escala da
    /// interface sendo um valor ajustável, uma lista única de 12 linhas de altura fixa
    /// acabaria cortando o botão de voltar assim que a escala subisse.
    /// </summary>
    public class ArsenalPanel : MonoBehaviour
    {
        private const float RowHeight = 34f;
        private const float RowSpacing = 4f;
        private const float SwatchSize = 22f;
        private const float Padding = 14f;
        private const float ColumnGap = 16f;
        private const float HeaderHeight = 30f;
        private const float HintHeight = 42f; // duas linhas: a instrução e o set atual
        private const float SectionHeight = 22f;
        private const float FooterHeight = 42f;

        private static readonly Color Locked = new Color(1f, 1f, 1f, 0.22f);
        private static readonly Color ChosenBackground = new Color(1f, 1f, 1f, 0.17f);
        private static readonly Color OwnedBackground = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color LockedBackground = new Color(1f, 1f, 1f, 0.02f);

        /// <summary>
        /// Uma linha da lista. As duas colunas usam a mesma linha; o que muda é o que cada
        /// uma responde quando perguntada — daí os delegates em vez de um "se for arma".
        /// </summary>
        private sealed class Row
        {
            public Func<bool> Owned;
            public Func<bool> Chosen;
            public Image Background;
            public Image Swatch;
            public Text Name;
            public Text Stats;
            public Text Mark;
            public Button Button;
            public Color Tint;
            public string Label;
            public string Description;
        }

        private const float AnimateSeconds = 0.14f;
        private const float OpenScale = 0.92f;

        private readonly List<Row> rows = new List<Row>();

        private GameObject overlay;
        private CanvasGroup overlayGroup;
        private RectTransform panelRect;
        private Text header;
        private Text hint;
        private Font font;
        private bool everShown;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public static ArsenalPanel Create(Transform parent, float columnWidth, Font font, Color buttonColor)
        {
            // A raiz fica sempre ativa e carrega o componente; quem some é o overlay.
            var root = new GameObject("ArsenalPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            HudLayout.Stretch(root.GetComponent<RectTransform>());

            var arsenal = root.AddComponent<ArsenalPanel>();
            arsenal.font = font;

            // Véu de tela cheia. O que impede o clique de atravessar e acertar os botões
            // do menu atrás é o raycastTarget desta Image, não a opacidade dela.
            var overlay = new GameObject("Overlay", typeof(RectTransform));
            overlay.transform.SetParent(root.transform, false);
            HudLayout.Stretch(overlay.GetComponent<RectTransform>());
            overlay.AddComponent<Image>().color = UITheme.Overlay;
            arsenal.overlayGroup = overlay.AddComponent<CanvasGroup>();

            arsenal.overlay = overlay;
            arsenal.Build(overlay.transform, columnWidth, buttonColor);
            arsenal.Hide();

            return arsenal;
        }

        public void Show()
        {
            Refresh();
            overlay.SetActive(true);
            transform.SetAsLastSibling(); // por cima de tudo que existir no canvas
            everShown = true;

            StopAllCoroutines();
            StartCoroutine(Animate(opening: true));
        }

        public void Hide()
        {
            // A primeira chamada, logo depois de montar o painel, só precisa desligar —
            // animar um fechamento que ninguém viu abrir seria uma piscada sem sentido.
            if (!everShown)
            {
                overlay.SetActive(false);
                return;
            }

            StopAllCoroutines();
            StartCoroutine(Animate(opening: false));
        }

        /// <summary>
        /// Abre com um pop sutil (cresce um pouco enquanto some o esmaecimento) e fecha ao
        /// contrário. Antes o painel só aparecia/sumia de um quadro pro outro — funcional,
        /// mas qualquer troca de tela no jogo merece um instante pra ler como transição.
        /// </summary>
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

        private void Build(Transform parent, float columnWidth, Color buttonColor)
        {
            int longestColumn = Mathf.Max(WeaponCatalog.Count, ArmorCatalog.Count);

            float width = Padding * 2f + columnWidth * 2f + ColumnGap;
            float height = Padding * 2f + HeaderHeight + HintHeight + SectionHeight + 6f
                           + longestColumn * RowHeight + (longestColumn - 1) * RowSpacing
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

            header = CreateText(panel.transform, "Header", 24, FontStyle.Bold, TextAnchor.MiddleCenter,
                Padding, width - Padding * 2f, -Padding, HeaderHeight);

            hint = CreateText(panel.transform, "Hint", 14, FontStyle.Italic, TextAnchor.MiddleCenter,
                Padding, width - Padding * 2f, -(Padding + HeaderHeight), HintHeight);

            float sectionTop = -(Padding + HeaderHeight + HintHeight);
            float rowsTop = sectionTop - SectionHeight - 6f;

            float leftX = Padding;
            float rightX = Padding + columnWidth + ColumnGap;

            CreateSection(panel.transform, "ARMAS", leftX, columnWidth, sectionTop);
            CreateSection(panel.transform, "ARMADURAS", rightX, columnWidth, sectionTop);

            BuildWeaponColumn(panel.transform, leftX, columnWidth, rowsTop);
            BuildArmorColumn(panel.transform, rightX, columnWidth, rowsTop);

            CreateFooterButton(panel.transform, buttonColor);
        }

        private void BuildWeaponColumn(Transform parent, float x, float width, float top)
        {
            for (int i = 0; i < WeaponCatalog.Count; i++)
            {
                WeaponDefinition weapon = WeaponCatalog.GetAt(i);

                Row row = CreateRow(parent, $"Weapon_{i}", x, width, top - i * (RowHeight + RowSpacing));
                row.Owned = () => WeaponVault.Contains(weapon);
                row.Chosen = () => WeaponLoadout.IsChosen(weapon);
                row.Tint = weapon.Tint;
                row.Label = weapon.DisplayName;
                row.Description = Describe(weapon);
                row.Swatch.sprite = WeaponIconSprite.Flat(weapon.Kind);
                row.Button.onClick.AddListener(() => { WeaponLoadout.Choose(weapon); Refresh(); });
            }
        }

        private void BuildArmorColumn(Transform parent, float x, float width, float top)
        {
            for (int i = 0; i < ArmorCatalog.Count; i++)
            {
                ArmorDefinition armor = ArmorCatalog.GetAt(i);

                Row row = CreateRow(parent, $"Armor_{i}", x, width, top - i * (RowHeight + RowSpacing));
                row.Owned = () => ArmorVault.Contains(armor);
                row.Chosen = () => ArmorVault.Contains(armor) && ArmorVault.IsChosen(armor);
                row.Tint = armor.Tint;
                row.Label = armor.DisplayName;
                row.Description = Describe(armor);
                row.Swatch.sprite = CombatSprites.Ring;
                row.Button.onClick.AddListener(() => { ArmorVault.Choose(armor); Refresh(); });
            }
        }

        private Row CreateRow(Transform parent, string name, float x, float width, float y)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, RowHeight);
            rect.anchoredPosition = new Vector2(x, y);

            var background = go.AddComponent<Image>();
            background.sprite = HudLayout.RoundedRect;
            background.type = Image.Type.Sliced;

            var button = go.AddComponent<Button>();
            button.targetGraphic = background;

            Image swatch = CreateSwatch(go.transform);
            float textLeft = 10f + SwatchSize + 10f;
            float markWidth = 76f;

            var row = new Row
            {
                Background = background,
                Swatch = swatch,
                Name = CreateText(go.transform, "Name", 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                    textLeft, width - textLeft - markWidth - 10f, -3f, 17f),
                Stats = CreateText(go.transform, "Stats", 12, FontStyle.Normal, TextAnchor.MiddleLeft,
                    textLeft, width - textLeft - 10f, -18f, 15f),
                Mark = CreateText(go.transform, "Mark", 12, FontStyle.Bold, TextAnchor.MiddleRight,
                    width - markWidth - 10f, markWidth, -9f, 17f),
                Button = button
            };

            rows.Add(row);
            return row;
        }

        private void CreateSection(Transform parent, string label, float x, float width, float y)
        {
            Text text = CreateText(parent, $"Section_{label}", 15, FontStyle.Bold, TextAnchor.MiddleLeft,
                x + 10f, width, y, SectionHeight);
            text.text = label;
            text.color = new Color(1f, 1f, 1f, 0.45f);
        }

        private void CreateFooterButton(Transform parent, Color color)
        {
            var go = new GameObject("Button_Close", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(200f, FooterHeight);
            rect.anchoredPosition = new Vector2(0f, Padding);

            var image = go.AddComponent<Image>();
            image.sprite = HudLayout.RoundedRect;
            image.type = Image.Type.Sliced;
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Hide);
            HudLayout.ApplyButtonColors(button, color);

            Text label = CreateText(go.transform, "Label", 18, FontStyle.Bold, TextAnchor.MiddleCenter,
                0f, 200f, 0f, FooterHeight);
            label.text = "Voltar";
            HudLayout.Stretch(label.rectTransform);
        }

        private void Refresh()
        {
            WeaponVault.EnsureStartingKit();
            ArmorVault.EnsureStartingKit();

            header.text = "ARSENAL";
            header.color = Color.white;

            // O que ele VAI levar de fato, incluindo os espaços deixados vazios. Antes a
            // dica era um texto fixo e o painel não dizia em lugar nenhum o que sairia
            // daqui — a única pista era o "LEVANDO" espalhado pelas linhas.
            hint.text = "clique para levar · clique no que está levando para deixar o espaço vazio" +
                        $"\n{DescribeLoadout()}";
            hint.color = new Color(1f, 1f, 1f, 0.55f);

            foreach (Row row in rows)
            {
                bool owned = row.Owned();
                bool chosen = owned && row.Chosen();

                row.Button.interactable = owned; // não dá pra levar o que não se tem
                row.Background.color = chosen ? ChosenBackground : (owned ? OwnedBackground : LockedBackground);

                row.Swatch.color = owned ? row.Tint : Locked;
                row.Name.text = row.Label;
                row.Name.color = owned ? row.Tint : Locked;

                row.Stats.text = owned ? row.Description : "ainda não trazida de uma fase";
                row.Stats.color = owned ? new Color(1f, 1f, 1f, 0.7f) : Locked;

                row.Mark.text = chosen ? "LEVANDO" : string.Empty;
                row.Mark.color = row.Tint;
            }
        }

        /// <summary>Uma linha com o set inteiro, para o jogador conferir sem ler as 12 linhas.</summary>
        private static string DescribeLoadout()
        {
            var parts = new List<string>();

            foreach (WeaponKind kind in (WeaponKind[])Enum.GetValues(typeof(WeaponKind)))
            {
                WeaponDefinition carried = WeaponLoadout.ForBattle(kind);
                parts.Add(carried != null ? carried.DisplayName : $"{KindName(kind)}: vazio");
            }

            parts.Add(ArmorVault.Chosen.DisplayName);
            return "levando:  " + string.Join("   ·   ", parts);
        }

        private static string KindName(WeaponKind kind) => kind switch
        {
            WeaponKind.Bow => "arco",
            WeaponKind.Hammer => "martelo",
            _ => "espada"
        };

        private static string Describe(WeaponDefinition weapon)
        {
            string extra = weapon.StunSeconds > 0f ? $"   ·   atordoa {weapon.StunSeconds:0.0}s"
                : weapon.KnockbackForce > 0f ? "   ·   arremessa"
                : string.Empty;

            return weapon.IsRanged
                ? $"dano {weapon.Damage:0} · {weapon.Cooldown:0.00}s · {weapon.StaminaCost:0} est · flecha {weapon.ProjectileSpeed:0.#}"
                : $"dano {weapon.Damage:0} · {weapon.Cooldown:0.00}s · {weapon.StaminaCost:0} est{extra}";
        }

        private static string Describe(ArmorDefinition armor) =>
            $"apara {armor.DamageReduction * 100f:0}% · {armor.MoveSpeedMultiplier:0.00}x vel · {armor.StaminaRegenMultiplier:0.00}x fôlego";

        private static Image CreateSwatch(Transform parent)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(SwatchSize, SwatchSize);
            rect.anchoredPosition = new Vector2(10f, 0f);

            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private Text CreateText(Transform parent, string name, int fontSize, FontStyle style,
            TextAnchor alignment, float x, float width, float y, float height)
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
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }
    }
}
