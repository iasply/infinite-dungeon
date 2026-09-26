using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.UI;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Barra de UI ligada a um <see cref="IResource"/>. O valor alvo só muda quando o
    /// recurso dispara Changed, mas o preenchimento DESLIZA até lá em vez de saltar — por
    /// isso existe um Update, ao contrário do resto das views da HUD: uma barra que pula
    /// de posição no mesmo quadro em que a vida cai é mais difícil de acompanhar do que uma
    /// que escorrega visivelmente até o novo valor.
    ///
    /// O preenchimento é feito redimensionando o RectTransform, e não com
    /// Image.fillAmount: um Image sem sprite ignora Image.Type.Filled (o Unity cai no
    /// mesh padrão, que desenha o retângulo inteiro), então fillAmount nunca teria efeito
    /// numa barra desenhada por código como esta.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ResourceBar : MonoBehaviour
    {
        private const float FillPadding = 2f;
        private const float SmoothSeconds = 0.18f;
        private const float DeniedFlashSeconds = 0.35f;

        private static readonly Color AffordableCostColor = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color UnaffordableCostColor = new Color(0.95f, 0.25f, 0.2f, 0.6f);
        private static readonly Color DeniedFlashColor = new Color(0.9f, 0.2f, 0.15f, 0.95f);

        private IResource source;
        private RectTransform fillRect;
        private Image fillImage;
        private Image backgroundImage;
        private Color backgroundBaseColor;
        private RectTransform costRect;
        private Image costImage;
        private Func<float, Color> colorForFraction;
        private Func<float> pendingCost;
        private bool subscribed;
        private Coroutine deniedFlash;

        private float displayedFraction = 1f;
        private float targetFraction = 1f;

        /// <summary>
        /// Monta a barra (fundo + preenchimento) como filha de <paramref name="parent"/>.
        /// </summary>
        /// <param name="colorForFraction">
        /// Opcional: recalcula a cor do preenchimento a cada quadro a partir da fração
        /// atual — é o que dá à vida o gradiente de alerta perto de zero. Sem isto a barra
        /// fica na cor fixa de <paramref name="fillColor"/>, como sempre foi.
        /// </param>
        /// <param name="pendingCost">
        /// Opcional: quanto do recurso o próximo golpe vai gastar, reavaliado todo quadro.
        /// Se der pra pagar, desenha uma faixa clara na ponta do preenchimento mostrando o
        /// pedaço que vai sumir. Se não der, desenha uma faixa VERMELHA logo depois do
        /// preenchimento — a largura dela é exatamente o quanto falta.
        /// </param>
        public static ResourceBar Create(Transform parent, string name, Vector2 size,
            Vector2 anchoredPosition, Color fillColor, Color backgroundColor,
            Func<float, Color> colorForFraction = null, Func<float> pendingCost = null)
        {
            var container = new GameObject(name, typeof(RectTransform));
            container.transform.SetParent(parent, false);

            var rect = container.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            var background = container.AddComponent<Image>();
            background.color = backgroundColor;
            background.raycastTarget = false;

            var inner = new GameObject("Inner", typeof(RectTransform));
            inner.transform.SetParent(container.transform, false);
            var innerRect = inner.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(FillPadding, FillPadding);
            innerRect.offsetMax = new Vector2(-FillPadding, -FillPadding);

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(inner.transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.pivot = new Vector2(0f, 0.5f);

            var fillImage = fill.AddComponent<Image>();
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            // Por cima do preenchimento (criado depois, na mesma inner): a faixa de custo
            // precisa aparecer sobre a barra, não atrás dela.
            var cost = new GameObject("CostPreview", typeof(RectTransform));
            cost.transform.SetParent(inner.transform, false);
            var costRect = cost.GetComponent<RectTransform>();
            costRect.anchorMin = new Vector2(0f, 0f);
            costRect.anchorMax = new Vector2(0f, 1f);
            costRect.offsetMin = Vector2.zero;
            costRect.offsetMax = Vector2.zero;

            var costImage = cost.AddComponent<Image>();
            costImage.color = new Color(1f, 1f, 1f, 0f);
            costImage.raycastTarget = false;

            var bar = container.AddComponent<ResourceBar>();
            bar.fillRect = fillRect;
            bar.fillImage = fillImage;
            bar.backgroundImage = background;
            bar.backgroundBaseColor = backgroundColor;
            bar.costRect = costRect;
            bar.costImage = costImage;
            bar.colorForFraction = colorForFraction;
            bar.pendingCost = pendingCost;
            return bar;
        }

        /// <summary>Passa a seguir <paramref name="resource"/> (e para de seguir o anterior).</summary>
        public void Bind(IResource resource)
        {
            Unsubscribe();
            source = resource;
            Subscribe();
            Redraw();
        }

        /// <summary>
        /// Pisca o fundo da barra em vermelho — o retorno de um ataque negado por falta do
        /// recurso. Sem isto, um clique sem estamina suficiente simplesmente não fazia nada
        /// visível, e parecia o jogo ter travado o input.
        /// </summary>
        public void FlashDenied()
        {
            if (deniedFlash != null)
            {
                StopCoroutine(deniedFlash);
            }

            deniedFlash = StartCoroutine(DeniedFlashRoutine());
        }

        private IEnumerator DeniedFlashRoutine()
        {
            float elapsed = 0f;
            while (elapsed < DeniedFlashSeconds)
            {
                elapsed += Time.deltaTime;
                float pulse = Mathf.Sin(Mathf.Clamp01(elapsed / DeniedFlashSeconds) * Mathf.PI);
                backgroundImage.color = Color.Lerp(backgroundBaseColor, DeniedFlashColor, pulse);
                yield return null;
            }

            backgroundImage.color = backgroundBaseColor;
            deniedFlash = null;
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

        private void OnResourceChanged(float current, float max)
        {
            targetFraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void Redraw()
        {
            if (fillRect == null || !SourceAlive())
            {
                return;
            }

            OnResourceChanged(source.Current, source.Max);
            displayedFraction = targetFraction;
            ApplyFraction(displayedFraction);
        }

        private void Update()
        {
            if (fillRect == null)
            {
                return;
            }

            // Sempre reaplica, mesmo parado no alvo: é o que deixa o gradiente de vida
            // (quando existe) pulsando perto de zero, e a faixa de custo acompanhando a
            // estamina regenerando quadro a quadro.
            displayedFraction = Mathf.MoveTowards(displayedFraction, targetFraction,
                Time.deltaTime / SmoothSeconds);
            ApplyFraction(displayedFraction);
            ApplyCostPreview();
        }

        private void ApplyFraction(float fraction)
        {
            Vector2 anchorMax = fillRect.anchorMax;
            anchorMax.x = Mathf.Clamp01(fraction);
            fillRect.anchorMax = anchorMax;

            // zera os offsets de novo: mexer nas âncoras mantém o tamanho absoluto e
            // reintroduziria uma folga à direita conforme a barra encolhe.
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            if (colorForFraction != null)
            {
                fillImage.color = colorForFraction(fraction);
            }
        }

        private void ApplyCostPreview()
        {
            if (pendingCost == null || !SourceAlive() || source.Max <= 0f)
            {
                return;
            }

            float cost = pendingCost();
            if (cost <= 0f)
            {
                SetCostAlpha(0f);
                return;
            }

            float currentFraction = Mathf.Clamp01(source.Current / source.Max);
            float costFraction = cost / source.Max;
            bool affordable = cost <= source.Current;

            float startFraction;
            float endFraction;

            if (affordable)
            {
                // o pedaço que vai sumir da barra no próximo golpe.
                startFraction = Mathf.Clamp01(currentFraction - costFraction);
                endFraction = currentFraction;
            }
            else
            {
                // o pedaço que FALTA: começa onde o preenchimento atual acaba e vai até
                // onde o custo cheio chegaria — a largura desse trecho É o quanto falta.
                startFraction = currentFraction;
                endFraction = Mathf.Clamp01(costFraction);
            }

            costRect.anchorMin = new Vector2(startFraction, 0f);
            costRect.anchorMax = new Vector2(endFraction, 1f);
            costRect.offsetMin = Vector2.zero;
            costRect.offsetMax = Vector2.zero;
            costImage.color = affordable ? AffordableCostColor : UnaffordableCostColor;
        }

        private void SetCostAlpha(float alpha)
        {
            Color c = costImage.color;
            c.a = alpha;
            costImage.color = c;
        }

        private void Subscribe()
        {
            if (subscribed || !SourceAlive() || !isActiveAndEnabled)
            {
                return;
            }

            source.Changed += OnResourceChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }

            source.Changed -= OnResourceChanged;
            subscribed = false;
        }

        // Um IResource é implementado por um MonoBehaviour: depois que o dono é
        // destruído a referência C# continua válida, mas o objeto Unity não. O operador
        // == da UnityEngine.Object só entra em ação se a referência for tipada como tal.
        private bool SourceAlive()
        {
            return source != null && (source is not UnityEngine.Object unityObject || unityObject != null);
        }
    }
}
