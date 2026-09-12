using UnityEngine;

namespace ProceduralHappy.Floor
{
    /// <summary>
    /// Prévia rápida da topologia da fase: um quadrado por sala (verde = inicial) e uma
    /// linha para cada conexão. Não sabe nada sobre presets/tiles — é só o "mapa".
    /// Use o LevelTileVisualizer (domínio Level) para ver o conteúdo real das salas.
    /// </summary>
    [RequireComponent(typeof(FloorGenerator))]
    public class FloorVisualizer : MonoBehaviour
    {
        [SerializeField] private float cellSize = 1.2f;
        [SerializeField] private Color normalRoomColor = Color.white;
        [SerializeField] private Color startRoomColor = Color.green;
        [SerializeField] private Color connectionColor = Color.gray;

        private FloorGenerator generator;
        private Sprite squareSprite;

        private void Awake()
        {
            generator = GetComponent<FloorGenerator>();
            squareSprite = CreateSquareSprite();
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

            if (generator.Generate())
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
            foreach (var kvp in generator.Cells)
            {
                Vector2Int pos = kvp.Key;
                FloorCell cell = kvp.Value;

                var go = new GameObject($"Cell_{pos.x}_{pos.y}");
                go.transform.SetParent(transform);
                go.transform.position = GridToWorld(pos);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = squareSprite;
                sr.color = cell.Type == FloorCellType.Start ? startRoomColor : normalRoomColor;

                foreach (var connection in cell.Connections)
                {
                    if (connection.x < pos.x || (connection.x == pos.x && connection.y < pos.y))
                    {
                        DrawConnection(pos, connection);
                    }
                }
            }
        }

        private void DrawConnection(Vector2Int a, Vector2Int b)
        {
            var go = new GameObject($"Connection_{a}_{b}");
            go.transform.SetParent(transform);

            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = connectionColor;
            lr.endColor = connectionColor;

            Vector3 worldA = GridToWorld(a);
            Vector3 worldB = GridToWorld(b);
            worldA.z = 0.1f;
            worldB.z = 0.1f;
            lr.SetPosition(0, worldA);
            lr.SetPosition(1, worldB);
        }

        private Vector3 GridToWorld(Vector2Int pos)
        {
            float offset = (generator.GridSize - 1) * cellSize / 2f;
            return new Vector3(pos.x * cellSize - offset, pos.y * cellSize - offset, 0f);
        }

        private void FitCameraToGrid()
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographicSize = generator.GridSize * cellSize * 0.6f;
        }

        private Sprite CreateSquareSprite()
        {
            const int size = 64;
            const int border = 4;

            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                    pixels[y * size + x] = isBorder ? Color.black : Color.white;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
