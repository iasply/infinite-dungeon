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
        private static Sprite roundedRect;

        /// <summary>
        /// Painel/botão com cantos arredondados, pronto pra usar como
        /// <see cref="Image.type"/> = <see cref="Image.Type.Sliced"/>. Um sprite só,
        /// reaproveitado por toda tela — é o que tira o jogo de "tudo é um retângulo
        /// colado na tela".
        /// </summary>
        public static Sprite RoundedRect => roundedRect != null ? roundedRect : (roundedRect = CreateRoundedRect());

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

        /// <summary>
        /// Estados de hover/pressed/disabled coerentes a partir de UMA cor base. Sem isto
        /// todo botão do jogo ficava só com o tint cinza padrão do Unity ao passar o mouse
        /// — nenhum feedback de "isto é clicável" além do cursor.
        /// </summary>
        public static void ApplyButtonColors(Button button, Color baseColor)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = baseColor;
            colors.highlightedColor = Scale(baseColor, 1.18f);
            colors.pressedColor = Scale(baseColor, 0.8f);
            colors.selectedColor = baseColor;
            colors.disabledColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.35f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private static Color Scale(Color color, float factor) => new Color(
            Mathf.Clamp01(color.r * factor),
            Mathf.Clamp01(color.g * factor),
            Mathf.Clamp01(color.b * factor),
            color.a);

        /// <summary>
        /// Retângulo com cantos de raio fixo, desenhado por distância (mesma família de
        /// técnica das formas de <see cref="Combat.CombatSprites"/>) e exportado com border
        /// pra fatiar em 9 sem esticar o canto.
        /// </summary>
        private static Sprite CreateRoundedRect()
        {
            const int size = 32;
            const float radius = 10f;

            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            var half = new Vector2(size / 2f, size / 2f);
            var b = half - Vector2.one * radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - half;
                    var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
                    float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
                    float dist = outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;

                    // meio pixel de antialiasing na borda: sem isto o canto arredondado
                    // fica serrilhado quando a UI escala a barra pra cima.
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size,
                0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
