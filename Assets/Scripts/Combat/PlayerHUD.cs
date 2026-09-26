using System;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.UI;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// HUD do jogador: barras de vida, estamina e adrenalina (com rótulo e prévia de custo),
    /// arsenal e armadura no canto superior esquerdo, e a ficha do item quando há uma arma
    /// no chão ao alcance. Cria o Canvas e tudo mais em runtime — não depende de nenhuma UI
    /// pré-montada.
    ///
    /// Aqui só acontece a montagem e a ligação (recurso -> barra, arma -> rótulo). A
    /// atualização é toda orientada a eventos, cada view escutando a sua fonte. Por isso
    /// esta classe não tem Update.
    ///
    /// O tamanho não está nestes números: eles são o desenho em 1x, e o
    /// <see cref="HudLayout"/> multiplica tudo pela escala global da interface.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Stamina))]
    public class PlayerHUD : MonoBehaviour
    {
        [SerializeField] private Vector2 barSize = new Vector2(200f, 18f);
        [SerializeField] private Vector2 margin = new Vector2(16f, -16f);
        [SerializeField] private float barSpacing = 6f;
        [SerializeField] private Color healthColor = UITheme.Health;
        [SerializeField] private Color staminaColor = UITheme.Stamina;
        [SerializeField] private Color adrenalineColor = UITheme.Adrenaline;
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.5f);

        [Header("Itens do jogador (canto esquerdo)")]
        [SerializeField] private float slotsWidth = 230f;
        [SerializeField] private float slotsGap = 10f;

        [Header("Ficha do item no chão")]
        [SerializeField] private Vector2 promptSize = new Vector2(420f, 88f);
        [SerializeField] private float promptBottomMargin = 28f;

        private const float ClusterPadding = 10f;
        private const float LabelHeight = 13f;
        private const float LabelGap = 2f;

        /// <summary>Altura total de uma linha (rótulo + barra) — o que se repete 3 vezes.</summary>
        private float RowHeight => LabelHeight + LabelGap + barSize.y;

        private GameObject canvasObject;

        // Start, e não Awake: as ligações leem o valor atual da fonte para o primeiro
        // desenho, e a ordem dos Awake entre componentes do mesmo GameObject não é
        // garantida — em Start, os Awake de Health/Stamina/PlayerCombat já rodaram.
        private void Start()
        {
            Transform canvas = BuildCanvas();
            BuildClusterPanel(canvas);

            var holder = GetComponent<IWeaponHolder>();

            BindBar(canvas, "HealthBar", 0, healthColor, GetComponent<Health>(), "VIDA", UITheme.HealthColor);

            Stamina stamina = GetComponent<Stamina>();
            ResourceBar staminaBar = BindBar(canvas, "StaminaBar", 1, staminaColor, stamina, "ESTAMINA",
                pendingCost: holder != null ? () => holder.CurrentWeapon != null ? holder.CurrentWeapon.StaminaCost : 0f : (Func<float>)null);

            // O alerta de "não dá" mora na própria barra: ela já sabe desenhar a prévia do
            // custo, então piscar vermelho quando o gasto é negado é a mesma barra reagindo
            // ao mesmo número, não um componente à parte inventando um segundo alerta.
            if (staminaBar != null && stamina != null)
            {
                stamina.Denied += _ => staminaBar.FlashDenied();
            }

            BindBar(canvas, "AdrenalineBar", 2, adrenalineColor, GetComponent<Adrenaline>(), "ADRENALINA");
            BindWeaponSlots(canvas);
            BindArmorLabel(canvas);
            BindInteractionPrompt(canvas);
        }

        private void OnDestroy()
        {
            // o Canvas é um objeto raiz próprio: sem isto ele sobreviveria ao player
            // (que é destruído ao morrer) como uma HUD congelada na tela.
            if (canvasObject != null)
            {
                Destroy(canvasObject);
            }
        }

        /// <summary>
        /// Painel atrás de todo o bloco de vida/estamina/adrenalina/arsenal/armadura — antes
        /// cada peça flutuava sozinha sobre o jogo, sem nada que dissesse "isto aqui é UM
        /// grupo". Criado antes das barras de propósito: sendo o primeiro filho, fica atrás
        /// de tudo o resto no Canvas.
        /// </summary>
        private void BuildClusterPanel(Transform canvas)
        {
            float top = margin.y;
            float bottom = SlotsTop() - WeaponSlots.HeightFor(slotCount) - 8f - ArmorLabel.Height;
            float width = Mathf.Max(barSize.x, slotsWidth);
            float height = top - bottom;

            var go = new GameObject("HudPanel", typeof(RectTransform));
            go.transform.SetParent(canvas, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width + ClusterPadding * 2f, height + ClusterPadding * 2f);
            rect.anchoredPosition = new Vector2(margin.x - ClusterPadding, margin.y + ClusterPadding);

            var image = go.AddComponent<Image>();
            image.color = UITheme.Panel;
            image.raycastTarget = false;
        }

        private ResourceBar BindBar(Transform canvas, string name, int order, Color color, IResource resource,
            string label, Func<float, Color> colorForFraction = null, Func<float> pendingCost = null)
        {
            if (resource == null)
            {
                return null;
            }

            // O rótulo mora ACIMA da barra, nunca em cima do preenchimento: a vida pulsa
            // entre vermelho e âmbar, a adrenalina é amarelo claro — texto branco sobre
            // qualquer uma dessas quase some, sombra ou não. Em cima, ele sempre está sobre
            // o painel escuro fixo, então o contraste nunca depende da cor de baixo.
            float rowTop = margin.y - order * (RowHeight + barSpacing);
            var labelPosition = new Vector2(margin.x, rowTop);
            var barPosition = new Vector2(margin.x, rowTop - LabelHeight - LabelGap);

            CreateBarLabel(canvas, labelPosition, barSize.x, label);

            ResourceBar bar = ResourceBar.Create(canvas, name, barSize, barPosition, color, backgroundColor,
                colorForFraction, pendingCost);
            bar.Bind(resource);
            return bar;
        }

        private static void CreateBarLabel(Transform canvas, Vector2 position, float width, string label)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(canvas, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, LabelHeight);
            rect.anchoredPosition = position;

            var text = go.AddComponent<Text>();
            text.font = HudLayout.Font;
            text.text = label;
            text.fontSize = 11;
            text.fontStyle = FontStyle.Bold;
            text.color = UITheme.TextPrimary;
            text.alignment = TextAnchor.LowerLeft;
            text.raycastTarget = false;
        }

        /// <summary>
        /// A arma vem por interface (IWeaponHolder), não pelo PlayerCombat: a HUD vive no
        /// domínio Combat e Player já depende dele — pedir o tipo concreto inverteria essa
        /// seta. É o mesmo motivo de as barras falarem com IResource.
        /// </summary>
        private void BindWeaponSlots(Transform canvas)
        {
            var holder = GetComponent<IWeaponHolder>();
            if (holder == null)
            {
                return;
            }

            // logo abaixo das duas barras, alinhado com elas na margem esquerda
            var position = new Vector2(margin.x, SlotsTop());

            WeaponSlots slots = WeaponSlots.Create(canvas, position, slotsWidth, HudLayout.Font);
            slots.Bind(holder);
        }

        private void BindArmorLabel(Transform canvas)
        {
            var worn = GetComponent<Armor>();
            if (worn == null)
            {
                return;
            }

            // logo abaixo das armas: é o mesmo tipo de informação, o que está equipado
            float below = SlotsTop() - WeaponSlots.HeightFor(slotCount) - 8f;

            ArmorLabel label = ArmorLabel.Create(canvas, new Vector2(margin.x, below), slotsWidth, HudLayout.Font);
            label.Bind(worn);
        }

        private void BindInteractionPrompt(Transform canvas)
        {
            var probe = GetComponent<IInteractionProbe>();
            if (probe == null)
            {
                return;
            }

            InteractionPrompt prompt = InteractionPrompt.Create(canvas, promptSize, promptBottomMargin, HudLayout.Font);
            prompt.Bind(probe);
        }

        /// <summary>Três linhas (rótulo + barra) agora: vida, estamina e adrenalina.</summary>
        private float SlotsTop() => margin.y - 3 * (RowHeight + barSpacing) - slotsGap;

        /// <summary>Quantas armas o jogador carrega — uma por forma.</summary>
        private static int slotCount => System.Enum.GetValues(typeof(WeaponKind)).Length;

        private Transform BuildCanvas()
        {
            // sortingOrder alto: a HUD fica por cima de qualquer outra UI da cena.
            // interactive: false — as barras e a ficha são só exibição, não recebem clique.
            Canvas canvas = HudLayout.CreateCanvas("PlayerHUD_Canvas", 100, interactive: false,
                scale: HudLayout.GameplayScale);
            canvasObject = canvas.gameObject;

            return canvasObject.transform;
        }
    }
}
