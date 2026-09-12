using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Sprites simples (círculo, quadrado) gerados uma única vez e reaproveitados por
    /// todo o sistema de combate (projéteis, flashes de golpe, barras de vida).
    /// </summary>
    public static class CombatSprites
    {
        private static Sprite circle;
        private static Sprite square;

        public static Sprite Circle => circle != null ? circle : (circle = CreateCircle());
        public static Sprite Square => square != null ? square : (square = CreateSquare());

        private static Sprite CreateCircle()
        {
            const int size = 16;
            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            float r = size / 2f;
            Vector2 center = new Vector2(r, r);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    pixels[y * size + x] = dist <= r ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSquare()
        {
            const int size = 8;
            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
