using UnityEngine;
using UnityEngine.UI;

namespace ProceduralHappy.UI
{
    /// <summary>
    /// Regras de tamanho e montagem compartilhadas por todas as HUDs do jogo (a do
    /// jogador e a do menu). Existe para a escala ser um número só: mexer aqui mexe em
    /// tudo de uma vez, em vez de multiplicar tamanho por tamanho em cada tela.
    /// </summary>
    public static class HudLayout
    {
        /// <summary>Tamanho das telas de menu. 1 = o desenho original.</summary>
        public const float MenuScale = 1.4f;

        /// <summary>
        /// Tamanho da HUD durante a partida. Maior que a do menu de propósito: o menu é
        /// lido parado, a HUD é lida de canto de olho no meio da luta.
        /// </summary>
        public const float GameplayScale = MenuScale * 1.5f;

        private static readonly Vector2 DesignResolution = new Vector2(1920f, 1080f);

        /// <summary>
        /// O CanvasScaler cresce a UI quando a tela é maior que a resolução de
        /// referência — então DIVIDIR a referência pela escala multiplica tudo por ela.
        /// É por isso que aumentar a HUD aqui não exige tocar em nenhum tamanho.
        /// </summary>
        public static Vector2 ReferenceResolutionFor(float scale) => DesignResolution / scale;

        /// <summary>Fonte embutida do Unity. Nome novo a partir do 2022: antes era Arial.ttf.</summary>
        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Canvas de tela cheia já escalado, pronto pra receber os elementos.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder, bool interactive, float scale)
        {
            var go = new GameObject(name);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolutionFor(scale);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (interactive)
            {
                // só quem tem botão precisa: sem isso o clique não chega na UI.
                go.AddComponent<GraphicRaycaster>();
            }

            return canvas;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
