using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Sprites gerados uma única vez e reaproveitados por todo o sistema de combate e
    /// pelos inimigos/itens: as formas base (círculo, quadrado, triângulo, hexágono, anel)
    /// e uma versão "sombreada" de cada uma — um gradiente radial simples, mais claro de um
    /// lado e mais escuro do outro, que dá volume ao corpo sem precisar de arte de verdade.
    /// O sombreamento é só brilho: a cor de cada entidade continua vindo do tint aplicado
    /// depois, então nada que já usa uma forma lisa quebra ao trocar pela sombreada.
    /// </summary>
    public static class CombatSprites
    {
        private static Sprite circle;
        private static Sprite square;
        private static Sprite diamond;
        private static Sprite triangle;
        private static Sprite hexagon;
        private static Sprite ring;
        private static Sprite halfMoon;

        private static Sprite shadedCircle;
        private static Sprite shadedDiamond;
        private static Sprite shadedTriangle;
        private static Sprite shadedHexagon;

        public static Sprite Circle => circle != null ? circle : (circle = Build(16, InsideCircle, shaded: false));
        public static Sprite Square => square != null ? square : (square = Build(8, InsideSquare, shaded: false));
        public static Sprite Diamond => diamond != null ? diamond : (diamond = Build(24, InsideDiamond, shaded: false));
        public static Sprite Triangle => triangle != null ? triangle : (triangle = Build(24, InsideTriangle, shaded: false));
        public static Sprite Hexagon => hexagon != null ? hexagon : (hexagon = Build(24, InsideHexagon, shaded: false));
        public static Sprite Ring => ring != null ? ring : (ring = Build(24, InsideRing, shaded: false));

        /// <summary>Meia lua — metade de um círculo, "abrindo" pra cima. É o corte da espada.</summary>
        public static Sprite HalfMoon => halfMoon != null ? halfMoon : (halfMoon = Build(32, InsideHalfMoon, shaded: false));

        /// <summary>
        /// Formas usadas pelo corpo de jogador/inimigo — o gradiente é o que faz não lerem
        /// chapadas. O losango é desenhado direto nesta orientação (não é um quadrado
        /// girado por transform): assim a identidade fica na textura, e nada que usa a
        /// forma precisa se preocupar em girar o objeto pra ela ler certo.
        /// </summary>
        public static Sprite ShadedCircle => shadedCircle != null ? shadedCircle : (shadedCircle = Build(32, InsideCircle, shaded: true));
        public static Sprite ShadedDiamond => shadedDiamond != null ? shadedDiamond : (shadedDiamond = Build(28, InsideDiamond, shaded: true));
        public static Sprite ShadedTriangle => shadedTriangle != null ? shadedTriangle : (shadedTriangle = Build(28, InsideTriangle, shaded: true));
        public static Sprite ShadedHexagon => shadedHexagon != null ? shadedHexagon : (shadedHexagon = Build(28, InsideHexagon, shaded: true));

        // --- máscaras: cada uma diz se o pixel (relativo ao centro, raio = size/2) está dentro da forma ---

        private static bool InsideCircle(Vector2 p, float r) => p.magnitude <= r;

        private static bool InsideSquare(Vector2 p, float r) => Mathf.Abs(p.x) <= r && Mathf.Abs(p.y) <= r;

        /// <summary>Quadrado girado 45° — desenhado na própria máscara, e não por rotação de transform.</summary>
        private static bool InsideDiamond(Vector2 p, float r) => Mathf.Abs(p.x) + Mathf.Abs(p.y) <= r;

        /// <summary>Triângulo equilátero de ponta pra cima, inscrito no mesmo raio do círculo.</summary>
        private static bool InsideTriangle(Vector2 p, float r)
        {
            for (int i = 0; i < 3; i++)
            {
                // normal de cada lado, apontando pra fora: apex em 90°, base em 210° e 330°.
                float angle = (90f + i * 120f) * Mathf.Deg2Rad;
                var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (Vector2.Dot(p, normal) > r * 0.5f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Hexágono regular: interseção de 6 meios-planos, um a cada 60°.</summary>
        private static bool InsideHexagon(Vector2 p, float r)
        {
            float apothem = r * 0.8660254f; // cos(30°)

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (Vector2.Dot(p, normal) > apothem)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Anel: dentro do círculo externo e fora do interno — a moldura da armadura.</summary>
        private static bool InsideRing(Vector2 p, float r) => p.magnitude <= r && p.magnitude >= r * 0.55f;

        /// <summary>Metade de cima de um círculo — "up" é o centro do corte.</summary>
        private static bool InsideHalfMoon(Vector2 p, float r) => p.magnitude <= r && p.y >= 0f;

        private static Sprite Build(int size, System.Func<Vector2, float, bool> mask, bool shaded)
        {
            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            float r = size / 2f;
            var center = new Vector2(r, r);

            // Luz fixa vindo de cima-esquerda: a mesma direção pra toda forma, senão cada
            // inimigo pareceria iluminado por um sol diferente.
            var lightDir = new Vector2(-0.45f, 0.6f).normalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - center;

                    if (!mask(p, r))
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    if (!shaded)
                    {
                        pixels[y * size + x] = Color.white;
                        continue;
                    }

                    Vector2 n = p.sqrMagnitude > 0.0001f ? p.normalized : Vector2.zero;
                    float lambert = Vector2.Dot(n, lightDir) * 0.5f + 0.5f; // 0..1
                    float brightness = Mathf.Lerp(0.72f, 1.15f, lambert);

                    pixels[y * size + x] = new Color(brightness, brightness, brightness, 1f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
