using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// As texturas dos tiles, carregadas uma vez de Assets/Resources/Tiles e
    /// reaproveitadas por todas as salas.
    ///
    /// São arquivos fixos, e não geradas em runtime: a aparência do jogo é conteúdo, e
    /// conteúdo se edita num editor de imagem e se vê no disco — não se depura lendo um
    /// laço de pixels. Elas são desenhadas a 32px por tile, então valem 1 unidade de mundo
    /// cada e casam com o tamanho de tile que o resto do código usa.
    ///
    /// A cor já vem na textura: o SpriteRenderer fica em branco. A RoomTilePalette continua
    /// existindo para o editor de presets e o visualizador de depuração, que desenham o
    /// mapa em cores chapadas — as texturas foram pintadas em cima dela.
    /// </summary>
    public static class TileSprites
    {
        private static Sprite wall;
        private static Sprite floor;
        private static Sprite door;
        private static Sprite pit;

        public static Sprite Wall => wall != null ? wall : (wall = Load("tile_wall"));
        public static Sprite Floor => floor != null ? floor : (floor = Load("tile_floor"));
        public static Sprite Door => door != null ? door : (door = Load("tile_door"));
        public static Sprite Pit => pit != null ? pit : (pit = Load("tile_pit"));

        private static Sprite Load(string name)
        {
            var sprite = Resources.Load<Sprite>($"Tiles/{name}");
            if (sprite == null)
            {
                Debug.LogError($"Textura de tile ausente: Assets/Resources/Tiles/{name}.png");
            }

            return sprite;
        }
    }
}
