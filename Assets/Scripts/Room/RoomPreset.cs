using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Sala pré-desenhada como uma matriz fixa 8x8 (64 células). Nenhuma sala é gerada
    /// do zero em runtime: a geração da fase só escolhe qual preset usar em cada posição
    /// e abre as portas (valor 2) nas direções em que existe conexão com outra sala.
    /// Todas as bordas do preset devem ser 0 (parede) por padrão.
    /// </summary>
    [CreateAssetMenu(fileName = "RoomPreset", menuName = "Procedural Happy/Room Preset")]
    public class RoomPreset : ScriptableObject
    {
        public const int Width = 32;
        public const int Height = 32;

        [SerializeField, HideInInspector]
        private int[] tiles = CreateDefaultTiles();

        public int GetTile(int x, int y) => tiles[y * Width + x];

        public void SetTile(int x, int y, int value) => tiles[y * Width + x] = value;

        /// <summary>Retorna uma cópia independente das células, para ser modificada por sala (ex: abrir portas).</summary>
        public int[] CloneTiles() => (int[])tiles.Clone();

        private static int[] CreateDefaultTiles()
        {
            var result = new int[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    bool isBorder = x == 0 || x == Width - 1 || y == 0 || y == Height - 1;
                    result[y * Width + x] = isBorder ? (int)RoomTile.Wall : (int)RoomTile.Floor;
                }
            }
            return result;
        }

        private void OnValidate()
        {
            if (tiles == null || tiles.Length != Width * Height)
            {
                tiles = CreateDefaultTiles();
            }
        }
    }
}
