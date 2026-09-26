using System;
using UnityEngine;
using ProceduralHappy.UI;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// HUD do jogador: barras de vida e estamina e o nome da arma no canto superior
    /// esquerdo, e a ficha do item quando há uma arma no chão ao alcance. Cria o Canvas e
    /// tudo mais em runtime — não depende de nenhuma UI pré-montada.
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

        private GameObject canvasObject;

        // Start, e não Awake: as ligações leem o valor atual da fonte para o primeiro
        // desenho, e a ordem dos Awake entre componentes do mesmo GameObject não é
        // garantida — em Start, os Awake de Health/Stamina/PlayerCombat já rodaram.
        private void Start()
        {
            Transform canvas = BuildCanvas();

            BindBar(canvas, "HealthBar", 0, healthColor, GetComponent<Health>(), UITheme.HealthColor);
            BindBar(canvas, "StaminaBar", 1, staminaColor, GetComponent<Stamina>());
            BindBar(canvas, "AdrenalineBar", 2, adrenalineColor, GetComponent<Adrenaline>());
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

        private void BindBar(Transform canvas, string name, int order, Color color, IResource resource,
            Func<float, Color> colorForFraction = null)
        {
            if (resource == null)
            {
                return;
            }

            var position = new Vector2(margin.x, margin.y - order * (barSize.y + barSpacing));
            ResourceBar bar = ResourceBar.Create(canvas, name, barSize, position, color, backgroundColor,
                colorForFraction);
            bar.Bind(resource);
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

        /// <summary>Três barras agora: vida, estamina e adrenalina.</summary>
        private float SlotsTop() => margin.y - 3 * (barSize.y + barSpacing) - slotsGap;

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
