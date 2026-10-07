using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Combat;

namespace ProceduralHappy.Player
{
    /// <summary>
    /// Movimento top-down simples (WASD / setas). Cria seu próprio visual (um círculo
    /// sombreado, mais um triângulo de mira) em runtime, então não depende de nenhum
    /// prefab ou sprite externo pra funcionar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6.4f; // 4 * 1.6
        [SerializeField] private float radius = CharacterBody.Radius;
        [SerializeField] private Color color = new Color(0.2f, 0.55f, 0.95f);

        /// <summary>
        /// Marca pra onde o jogador está apontando. Ela é o mesmo triângulo usado como
        /// ícone do arco (<see cref="Weapons.WeaponIconSprite"/>) — não é decoração, é
        /// leitura de jogo: com armas de mira livre, a direção do próximo golpe não é óbvia
        /// só pela posição do corpo, redondo em qualquer ângulo.
        /// </summary>
        private Transform aimMarker;

        [Header("Dash (espaço)")]
        [SerializeField] private float dashSpeed = 19f;
        [SerializeField] private float dashDuration = 0.15f;
        [SerializeField] private float dashCooldown = 0.35f;
        [SerializeField] private float dashStaminaCost = 25f;

        private Rigidbody2D rb;
        private Armor armor;
        private Stamina stamina;
        private SpriteRenderer sprite;
        private Vector2 moveInput;

        private Vector2 dashDirection;
        private float dashRemaining;
        private float dashCooldownRemaining;
        private float trailTimer;

        /// <summary>Última direção cardeal de movimento — usada pelos ataques corpo a corpo.</summary>
        public Vector2Int FacingDirection { get; private set; } = Vector2Int.down;

        /// <summary>True enquanto o impulso do dash está mandando no corpo.</summary>
        public bool IsDashing => dashRemaining > 0f;

        /// <summary>Segundos que faltam para o impulso do dash acabar (0 fora do dash). Os inimigos usam para antecipar onde ele para.</summary>
        public float DashRemaining => Mathf.Max(0f, dashRemaining);

        /// <summary>
        /// True enquanto uma habilidade especial está empurrando o Rigidbody por conta
        /// própria (o dash da espada, a investida do martelo). Sem isto, o FixedUpdate abaixo
        /// reescrevia a velocidade pro que as teclas dizem no PRÓXIMO passo físico — e como
        /// a habilidade só atualiza a velocidade uma vez por quadro renderizado, ela perdia a
        /// disputa contra o FixedUpdate quase sempre, e o "dash" não saía do lugar.
        /// </summary>
        public bool AbilityControl { get; set; }

        private void Awake()
        {
            gameObject.tag = "Player";

            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            armor = GetComponent<Armor>();
            stamina = GetComponent<Stamina>();

            var col = GetComponent<CircleCollider2D>();
            col.radius = radius;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
            {
                sprite = gameObject.AddComponent<SpriteRenderer>();
            }
            sprite.sprite = CombatSprites.ShadedCircle;
            sprite.color = color;
            sprite.sortingOrder = 2;

            aimMarker = CreateAimMarker();
        }

        private Transform CreateAimMarker()
        {
            var go = new GameObject("AimMarker", typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * (radius * 0.9f);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Triangle;
            renderer.color = Color.Lerp(color, Color.white, 0.5f);
            renderer.sortingOrder = 3;

            return go.transform;
        }

        private void Update()
        {
            if (ProceduralHappy.Game.PauseMenu.IsPaused)
            {
                moveInput = Vector2.zero;
                return;
            }

            moveInput = ReadMoveInput();
            UpdateFacing();
            HandleDash();
            UpdateAimMarker();
        }

        /// <summary>
        /// Gira e desloca o triângulo pra borda do corpo, na direção atual. Segue
        /// <see cref="FacingDirection"/> — o mesmo valor que <see cref="FaceTowards"/> muda
        /// na hora do golpe — então a marca aponta pro golpe que vai sair, não pra onde os
        /// pés andaram por último.
        /// </summary>
        private void UpdateAimMarker()
        {
            Vector2 direction = ((Vector2)FacingDirection).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

            aimMarker.localRotation = Quaternion.Euler(0f, 0f, angle);
            aimMarker.localPosition = (Vector3)(direction * (radius * 0.85f));
        }

        /// <summary>
        /// Dash no espaço, na direção que as teclas estão apontando AGORA.
        ///
        /// A direção sai do mesmo <see cref="moveInput"/> do andar, e é isso que resolve os
        /// dois casos de uma vez: teclas opostas já se cancelam lá (W+S vira zero, e sem
        /// direção não há dash), e duas teclas que não se opõem somam numa diagonal.
        ///
        /// Custa estamina, então ele disputa com o ataque a mesma barra: fugir de um golpe
        /// é deixar de dar um. Sem esse custo o dash seria só uma forma melhor de andar.
        /// </summary>
        private void HandleDash()
        {
            dashCooldownRemaining -= Time.deltaTime;

            if (IsDashing)
            {
                dashRemaining -= Time.deltaTime;
                LeaveTrail();
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.spaceKey.wasPressedThisFrame || dashCooldownRemaining > 0f)
            {
                return;
            }

            // Sem tecla nenhuma, o dash sai para onde o personagem está virado — parado e
            // sem reação, o espaço pareceria uma tecla quebrada.
            Vector2 direction = moveInput != Vector2.zero
                ? moveInput
                : ((Vector2)FacingDirection).normalized;

            if (direction == Vector2.zero || stamina == null || !stamina.TrySpend(dashStaminaCost))
            {
                return;
            }

            dashDirection = direction;
            dashRemaining = dashDuration;
            dashCooldownRemaining = dashCooldown;
            trailTimer = 0f;

            FacingDirection = ToEightWay(direction);
        }

        /// <summary>
        /// Rastro de cópias esmaecendo atrás do personagem. Num dash de 0,15s o corpo só
        /// aparece deslocado no quadro seguinte; sem o rastro, o movimento lê como um
        /// teletransporte em vez de um impulso.
        /// </summary>
        private void LeaveTrail()
        {
            const float interval = 0.03f;

            trailTimer -= Time.deltaTime;
            if (trailTimer > 0f)
            {
                return;
            }

            trailTimer = interval;
            Afterimage.Spawn(sprite, 0.22f, 0.45f);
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
            if (AbilityControl)
            {
                return; // uma habilidade está no comando do corpo agora
            }

            // Armadura pesada anda menos. Lido aqui e nao guardado: trocar de armadura
            // muda a velocidade no frame seguinte, sem evento nenhum.
            float armorFactor = armor != null ? armor.MoveSpeedMultiplier : 1f;

            if (IsDashing)
            {
                // O dash ignora o que as teclas dizem agora: você se comprometeu com uma
                // direção ao apertar espaço. Soltar a tecla no meio não freia o impulso.
                rb.linearVelocity = dashDirection * (dashSpeed * armorFactor);
                return;
            }

            rb.linearVelocity = moveInput * (moveSpeed * armorFactor);
        }
    }
}
