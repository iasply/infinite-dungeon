using UnityEngine;
using ProceduralHappy.UI;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Barra de vida simples flutuando no mundo, acima do objeto (2 sprites: fundo e
    /// preenchimento). Usada pelos inimigos, que não têm HUD de tela própria.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(1.1f, 0.28f);
        [SerializeField] private float yOffset = 0.7f;

        private const float SmoothSeconds = 0.18f;

        private Health health;
        private Transform fillTransform;
        private SpriteRenderer fillRenderer;

        private float displayedFraction = 1f;
        private float targetFraction = 1f;

        private void Awake()
        {
            health = GetComponent<Health>();

            var bg = new GameObject("HealthBarBg");
            bg.transform.SetParent(transform);
            bg.transform.localPosition = new Vector3(0f, yOffset, 0f);
            bg.transform.localScale = new Vector3(size.x, size.y, 1f);
            var bgRenderer = bg.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = CombatSprites.Square;
            bgRenderer.color = new Color(0f, 0f, 0f, 0.6f);
            bgRenderer.sortingOrder = 10;

            var fill = new GameObject("HealthBarFill");
            fill.transform.SetParent(transform);
            fill.transform.localPosition = new Vector3(0f, yOffset, -0.01f);
            fill.transform.localScale = new Vector3(size.x, size.y, 1f);
            fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = CombatSprites.Square;
            fillRenderer.color = UITheme.Health;
            fillRenderer.sortingOrder = 11;

            fillTransform = fill.transform;
        }

        private void OnEnable()
        {
            health.Changed += OnHealthChanged;
        }

        private void OnDisable()
        {
            health.Changed -= OnHealthChanged;
        }

        private void Start()
        {
            targetFraction = displayedFraction = Fraction(health.Current, health.Max);
            Apply(displayedFraction);
        }

        private void OnHealthChanged(float current, float max)
        {
            targetFraction = Fraction(current, max);
        }

        private void Update()
        {
            // Sempre reaplica, mesmo já no alvo: é o pulso do gradiente de vida baixa
            // continuando a piscar em vez de congelar na última cor lida.
            displayedFraction = Mathf.MoveTowards(displayedFraction, targetFraction,
                Time.deltaTime / SmoothSeconds);
            Apply(displayedFraction);
        }

        private void Apply(float fraction)
        {
            Vector3 scale = fillTransform.localScale;
            scale.x = size.x * fraction;
            fillTransform.localScale = scale;

            // mantém a barra alinhada à esquerda conforme encolhe.
            float offsetX = -(size.x - scale.x) * 0.5f;
            fillTransform.localPosition = new Vector3(offsetX, yOffset, -0.01f);

            fillRenderer.color = UITheme.HealthColor(fraction);
        }

        private static float Fraction(float current, float max) =>
            max > 0f ? Mathf.Clamp01(current / max) : 0f;
    }
}
