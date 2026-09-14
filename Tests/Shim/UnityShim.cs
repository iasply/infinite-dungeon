// Shim mÃƒÂ­nimo das APIs do UnityEngine usadas pelo domÃƒÂ­nio Room, sÃƒÂ³ para conseguir
// rodar o RoomDecorator REAL fora do editor. Nada aqui ÃƒÂ© cÃƒÂ³digo do projeto.
using System;

namespace UnityEngine
{
    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x;
        public int y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }

        public static Vector2Int up => new Vector2Int(0, 1);
        public static Vector2Int down => new Vector2Int(0, -1);
        public static Vector2Int left => new Vector2Int(-1, 0);
        public static Vector2Int right => new Vector2Int(1, 0);
        public static Vector2Int zero => new Vector2Int(0, 0);

        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
        public static Vector2Int operator *(Vector2Int a, int k) => new Vector2Int(a.x * k, a.y * k);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);

        public bool Equals(Vector2Int other) => this == other;
        public override bool Equals(object o) => o is Vector2Int v && Equals(v);
        public override int GetHashCode() => x * 397 ^ y;
        public override string ToString() => $"({x}, {y})";
    }

    public struct RectInt
    {
        public int xMin, yMin, width, height;
        public RectInt(int xMin, int yMin, int width, int height)
        { this.xMin = xMin; this.yMin = yMin; this.width = width; this.height = height; }

        public int xMax => xMin + width;
        public int yMax => yMin + height;

        public bool Contains(Vector2Int p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color magenta => new Color(1, 0, 1);
    }

    public static class Mathf
    {
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public const float Rad2Deg = 57.29578f;
        public const float Deg2Rad = 0.0174532924f;
        public static float Atan2(float y, float x) => (float)System.Math.Atan2(y, x);
        public static float Cos(float v) => (float)System.Math.Cos(v);
        public static float Sin(float v) => (float)System.Math.Sin(v);
        public static int RoundToInt(float v) => (int)System.Math.Round(v, System.MidpointRounding.AwayFromZero);
        public static float Sqrt(float v) => (float)System.Math.Sqrt(v);
    }

    public static class Random
    {
        private static System.Random rng = new System.Random(12345);
        public static void Reseed(int seed) => rng = new System.Random(seed);
        public static float value => (float)rng.NextDouble();
        public static int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : rng.Next(minInclusive, maxExclusive);
    }

    public class ScriptableObject { }
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute
    { public string fileName; public string menuName; }
}

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0f, 0f);
    }
}

namespace UnityEngine
{
    /// <summary>Shim: guarda em memÃƒÂ³ria, como o PlayerPrefs guardaria em disco.</summary>
    public static class PlayerPrefs
    {
        private static readonly System.Collections.Generic.Dictionary<string, int> store = new();
        public static int GetInt(string key, int fallback) => store.TryGetValue(key, out int v) ? v : fallback;
        public static void SetInt(string key, int value) => store[key] = value;
        public static void Save() { }
    }
}
