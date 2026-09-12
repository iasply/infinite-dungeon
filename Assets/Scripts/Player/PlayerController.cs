using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Combat;

namespace ProceduralHappy.Player
{
    /// <summary>
    /// Movimento top-down simples (WASD / setas). Cria seu próprio visual (um círculo)
    /// em runtime, então não depende de nenhum prefab ou sprite externo pra funcionar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6.4f; // 4 * 1.6
        [SerializeField] private float radius = CharacterBody.Radius;
        [SerializeField] private Color color = new Color(0.2f, 0.55f, 0.95f);

        private Rigidbody2D rb;
        private Armor armor;
        private Vector2 moveInput;

        /// <summary>Última direção cardeal de movimento — usada pelos ataques corpo a corpo.</summary>
        public Vector2Int FacingDirection { get; private set; } = Vector2Int.down;

        private void Awake()
        {
            gameObject.tag = "Player";

            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            armor = GetComponent<Armor>();

            var col = GetComponent<CircleCollider2D>();
            col.radius = radius;

            var sr = GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = gameObject.AddComponent<SpriteRenderer>();
            }
            sr.sprite = CreateCircleSprite();
            sr.color = color;
            sr.sortingOrder = 2;
        }

        private void Update()
        {
            moveInput = ReadMoveInput();
            UpdateFacing();
        }

        private void UpdateFacing()
        {
            if (moveInput == Vector2.zero)
            {
                return;
            }

            FacingDirection = ToEightWay(moveInput);
        }

        /// <summary>
        /// Vira o personagem para a direção de 8 lados mais próxima da dada. É o que o
        /// ataque usa para o clique mandar no lado do golpe: quem mira decide para onde se
        /// está virado, não para onde se estava andando.
        /// </summary>
        public void FaceTowards(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            FacingDirection = ToEightWay(direction);
        }

        /// <summary>
        /// As 8 direções, em ordem de ângulo a partir da direita e girando anti-horário —
        /// a ordem importa: o índice é o ângulo dividido por 45.
        /// </summary>
        private static readonly Vector2Int[] EightWay =
        {
            new Vector2Int(1, 0),    //   0°
            new Vector2Int(1, 1),    //  45°
            new Vector2Int(0, 1),    //  90°
            new Vector2Int(-1, 1),   // 135°
            new Vector2Int(-1, 0),   // 180°
            new Vector2Int(-1, -1),  // 225°
            new Vector2Int(0, -1),   // 270°
            new Vector2Int(1, -1)    // 315°
        };

        /// <summary>
        /// Direção livre -> a mais próxima entre as 8. O jogo continua em grade, mas agora
        /// a grade inclui as diagonais: o golpe sai girado 45° e cobre a quina.
        /// </summary>
        private static Vector2Int ToEightWay(Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            int octant = Mathf.RoundToInt(angle / 45f);

            return EightWay[((octant % 8) + 8) % 8];
        }

        private static Vector2 ReadMoveInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            Vector2 input = Vector2.zero;

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;

            return input.normalized;
        }

        private void FixedUpdate()
        {
            // Armadura pesada anda menos. Lido aqui e nao guardado: trocar de armadura
            // muda a velocidade no frame seguinte, sem evento nenhum.
            float speed = moveSpeed * (armor != null ? armor.MoveSpeedMultiplier : 1f);
            rb.linearVelocity = moveInput * speed;
        }

        private Sprite CreateCircleSprite()
        {
            const int size = 32;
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
    }
}
