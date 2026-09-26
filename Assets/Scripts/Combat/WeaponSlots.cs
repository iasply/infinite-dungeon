using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// As três armas do jogador, uma por linha, no canto esquerdo: tecla, cor e nome. A
    /// equipada fica acesa; as outras ficam apagadas. Como a variação de cada arma é
    /// sorteada por partida e pode trocar com um drop, sem esta lista o jogador só
    /// descobriria o que tem nos outros slots apertando 1/2/3 e lendo um rótulo por vez.
    ///
    /// Mesmo arranjo da ResourceBar: só redesenha quando o <see cref="IWeaponHolder"/>
    /// avisa que algo mudou. Não tem Update.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class WeaponSlots : MonoBehaviour
    {
        private const float RowHeight = 26f;
        private const float RowSpacing = 4f;
        private const float SwatchSize = 16f;
        private const float Padding = 7f;

        private static readonly Color SelectedBackground = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Color IdleBackground = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color IdleText = new Color(1f, 1f, 1f, 0.5f);
        private static readonly Color EmptyText = new Color(1f, 1f, 1f, 0.3f);
        private static readonly Color EmptySwatch = new Color(1f, 1f, 1f, 0.12f);

        private IWeaponHolder holder;
        private bool subscribed;

        private readonly List<Row> rows = new List<Row>();
        private Transform container;
        private Font font;
        private float rowWidth;

        private sealed class Row
        {
            public Image Background;
            public Image Swatch;
            public Text Key;
            public Text Name;
        }

        /// <summary>Altura total que a lista ocupa, para quem for empilhar algo abaixo dela.</summary>
        public static float HeightFor(int slotCount) =>
            slotCount * RowHeight + Mathf.Max(0, slotCount - 1) * RowSpacing;

        public static WeaponSlots Create(Transform parent, Vector2 anchoredPosition, float width, Font font)
        {
            var go = new GameObject("WeaponSlots", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = anchoredPosition;

            var slots = go.AddComponent<WeaponSlots>();
            slots.container = go.transform;
            slots.font = font;
            slots.rowWidth = width;

            return slots;
        }

        public void Bind(IWeaponHolder weaponHolder)
        {
            Unsubscribe();
            holder = weaponHolder;
            Subscribe();
            Rebuild();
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

        private void OnWeaponChanged(WeaponDefinition _) => Redraw();

        /// <summary>Cria uma linha por arma. Roda uma vez: a quantidade de slots não muda.</summary>
        private void Rebuild()
        {
            foreach (Row row in rows)
            {
                Destroy(row.Background.gameObject);
            }
            rows.Clear();

            if (!HolderAlive())
            {
                return;
            }

            for (int i = 0; i < holder.Loadout.Count; i++)
            {
                rows.Add(CreateRow(i));
            }

            Redraw();
        }

        private Row CreateRow(int index)
        {
            var go = new GameObject($"Slot_{index + 1}", typeof(RectTransform));
            go.transform.SetParent(container, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(rowWidth, RowHeight);
            rect.anchoredPosition = new Vector2(0f, -index * (RowHeight + RowSpacing));

            var background = go.AddComponent<Image>();
            background.raycastTarget = false;

            float x = Padding;

            Text key = CreateText(go.transform, "Key", (index + 1).ToString(), 14, FontStyle.Bold, x, 14f);
            x += 14f + 6f;

            Image swatch = CreateSwatch(go.transform, x);
            x += SwatchSize + 8f;

            Text nameText = CreateText(go.transform, "Name", string.Empty, 14, FontStyle.Normal,
                x, rowWidth - x - Padding);

            return new Row { Background = background, Swatch = swatch, Key = key, Name = nameText };
        }

        private static Image CreateSwatch(Transform parent, float x)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(SwatchSize, SwatchSize);
            rect.anchoredPosition = new Vector2(x, 0f);

            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize,
            FontStyle style, float x, float width)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, RowHeight);
            rect.anchoredPosition = new Vector2(x, 0f);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;

            return text;
        }

        private void Redraw()
        {
            if (!HolderAlive() || rows.Count == 0)
            {
                return;
            }

            IReadOnlyList<WeaponDefinition> loadout = holder.Loadout;

            // Comparado por ESPAÇO, e não pela arma: dois espaços vazios são ambos null e
            // sairiam os dois marcados como selecionados.
            int selectedSlot = (int)holder.CurrentKind;

            for (int i = 0; i < rows.Count && i < loadout.Count; i++)
            {
                WeaponDefinition weapon = loadout[i];
                bool selected = i == selectedSlot;
                Row row = rows[i];

                row.Background.color = selected ? SelectedBackground : IdleBackground;
                row.Key.color = selected ? Color.white : IdleText;

                if (weapon == null)
                {
                    // Espaço que o jogador deixou aberto de propósito, esperando um achado.
                    row.Name.text = "— vazio —";
                    row.Name.color = EmptyText;
                    row.Swatch.sprite = null;
                    row.Swatch.color = EmptySwatch;
                    continue;
                }

                row.Name.text = weapon.DisplayName;

                // A forma (losango/triângulo/hexágono) e a cor da arma são as mesmas do
                // inimigo que a usava e do flash do golpe, então o ícone aceso já identifica
                // o que está na mão sem ler o nome.
                row.Swatch.sprite = WeaponIconSprite.Flat(weapon.Kind);
                row.Swatch.color = selected ? weapon.Tint : Dim(weapon.Tint);
                row.Name.color = selected ? weapon.Tint : IdleText;
            }
        }

        private static Color Dim(Color color) =>
            new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 1f);

        private void Subscribe()
        {
            if (subscribed || !HolderAlive() || !isActiveAndEnabled)
            {
                return;
            }

            holder.WeaponChanged += OnWeaponChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            holder.WeaponChanged -= OnWeaponChanged;
            subscribed = false;
        }

        // Mesmo cuidado da ResourceBar: o dono é um MonoBehaviour, então depois de
        // destruído a referência C# continua válida mas o objeto Unity não.
        private bool HolderAlive() =>
            holder != null && (holder is not Object unityObject || unityObject != null);
    }
}
