using UnityEngine;
using UnityEngine.UI;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Barra de UI ligada a um <see cref="IResource"/>. Se redesenha somente quando o
    /// recurso dispara Changed — não existe Update aqui de propósito: a barra é uma
    /// view burra, quem manda é o evento.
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

        private IResource source;
        private RectTransform fillRect;
        private bool subscribed;

        /// <summary>Monta a barra (fundo + preenchimento) como filha de <paramref name="parent"/>.</summary>
        public static ResourceBar Create(Transform parent, string name, Vector2 size,
            Vector2 anchoredPosition, Color fillColor, Color backgroundColor)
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

            var bar = container.AddComponent<ResourceBar>();
            bar.fillRect = fillRect;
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
            SetFraction(max > 0f ? current / max : 0f);
        }

        private void Redraw()
        {
            if (fillRect == null || !SourceAlive())
            {
                return;
            }

            OnResourceChanged(source.Current, source.Max);
        }

        private void SetFraction(float fraction)
        {
            Vector2 anchorMax = fillRect.anchorMax;
            anchorMax.x = Mathf.Clamp01(fraction);
            fillRect.anchorMax = anchorMax;

            // zera os offsets de novo: mexer nas âncoras mantém o tamanho absoluto e
            // reintroduziria uma folga à direita conforme a barra encolhe.
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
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
