using UnityEngine;
using ProceduralHappy.Room;

namespace ProceduralHappy.Level
{
    /// <summary>
    /// Visualizador de depuração: desenha a fase INTEIRA de uma vez, tile a tile (cada
    /// sala macro expandida no seu preset real 8x8), colorida pela RoomTilePalette.
    /// Não é usado durante o gameplay — para isso veja LevelRuntime. Pressione R para
    /// regenerar.
    /// </summary>
    [RequireComponent(typeof(LevelAssembler))]
    public class LevelTileVisualizer : MonoBehaviour
    {
        [SerializeField] private float tileSize = 0.25f;

        private LevelAssembler assembler;
        private Sprite tileSprite;

        private void Awake()
        {
            assembler = GetComponent<LevelAssembler>();
            tileSprite = CreateSquareSprite();
        }

        private void Start()
        {
            GenerateAndDraw();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                GenerateAndDraw();
            }
        }

        private void GenerateAndDraw()
        {
            Clear();

            if (assembler.Assemble())
            {
                Draw();
                FitCameraToGrid();
            }
        }

        private void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private void Draw()
        {
            float roomWorldSize = RoomPreset.Width * tileSize;
            float offset = (assembler.FloorGenerator.GridSize - 1) * roomWorldSize / 2f;

            foreach (var kvp in assembler.Rooms)
            {
                Vector2Int roomPos = kvp.Key;
                RoomInstance room = kvp.Value;

                Vector3 roomOrigin = new Vector3(
                    roomPos.x * roomWorldSize - offset,
                    roomPos.y * roomWorldSize - offset,
                    0f);

                for (int y = 0; y < RoomPreset.Height; y++)
                {
                    for (int x = 0; x < RoomPreset.Width; x++)
                    {
                        int value = room.GetTile(x, y);

                        var go = new GameObject($"Tile_{x}_{y}");
                        go.transform.SetParent(transform);
                        go.transform.position = roomOrigin + new Vector3(x * tileSize, y * tileSize, 0f);

                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = tileSprite;
                        sr.color = RoomTilePalette.GetColor(value);
                    }
                }
            }
        }

        private void FitCameraToGrid()
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            float worldSize = assembler.FloorGenerator.GridSize * RoomPreset.Width * tileSize;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographicSize = worldSize * 0.55f;
        }

        private Sprite CreateSquareSprite()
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
