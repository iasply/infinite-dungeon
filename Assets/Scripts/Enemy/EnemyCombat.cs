using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Room;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Orquestra a IA do inimigo: acha o player, persegue (pelo caminho do Dijkstra da
    /// sala) ou fica parado, e ataca — mas quem decide COMO o golpe sai é a
    /// IEnemyAttackStrategy da forma da arma, e QUANTO ele dói é a WeaponDefinition.
    ///
    /// Cada inimigo é armado no nascimento com uma das 9 armas do jogo, sorteada pelo
    /// <see cref="EnemyArsenal"/> — as mesmas do jogador, com os números puxados pra baixo.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Stamina), typeof(Rigidbody2D))]
    public class EnemyCombat : MonoBehaviour
    {
        [SerializeField] private float tileSize = 1f;

        [Header("Detecção (usada por quem ataca de longe)")]
        [SerializeField] private float detectionRange = 6f;

        private static readonly BoxHitStrategy BoxHit = new BoxHitStrategy();
        private static readonly ProjectileStrategy Ranged = new ProjectileStrategy();

        private Stamina stamina;
        private Rigidbody2D rb;
        private Transform player;
        private RoomPathfinder pathfinder;
        private Armor armor;
        private Stagger stagger;
        private float cooldownTimer;
        private Vector2 moveDirection;

        private WeaponDefinition weapon;
        private float chaseSpeed;

        /// <summary>A arma deste inimigo. Se não for definida, ele se arma sozinho no Awake.</summary>
        public WeaponDefinition Weapon
        {
            get => weapon;
            set
            {
                weapon = value;
                chaseSpeed = EnemyArsenal.ChaseSpeed(weapon);
            }
        }

        public float TileSize
        {
            get => tileSize;
            set => tileSize = value;
        }

        private IEnemyAttackStrategy Strategy => weapon.IsRanged ? Ranged : (IEnemyAttackStrategy)BoxHit;

        private void Awake()
        {
            stamina = GetComponent<Stamina>();
            rb = GetComponent<Rigidbody2D>();
            armor = GetComponent<Armor>();
            stagger = GetComponent<Stagger>();

            if (weapon == null)
            {
                Weapon = EnemyArsenal.RandomWeapon();
            }
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;

            // o inimigo é filho do RoomRuntime, que é quem monta o mapa de custo da sala
            pathfinder = GetComponentInParent<RoomPathfinder>();
        }

        private void Update()
        {
            // Atordoado pelo martelo ou voando pela espada: o corpo não é dele agora.
            // Sair antes de decidir movimento E ataque é o que faz o atordoamento valer
            // alguma coisa — travar só o pé deixaria ele atacando parado.
            if (player == null || (stagger != null && stagger.IsStaggered))
            {
                moveDirection = Vector2.zero;
                return;
            }

            IEnemyAttackStrategy strategy = Strategy;
            float distance = Vector2.Distance(transform.position, player.position);
            float engageRange = strategy.GetEngageRange(weapon, tileSize, detectionRange);

            moveDirection = strategy.ChasesPlayer && distance > engageRange ? ChaseDirection() : Vector2.zero;

            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer > 0f || distance > engageRange)
            {
                return;
            }

            if (stamina.TrySpend(weapon.StaminaCost))
            {
                var context = new EnemyAttackContext(gameObject, transform.position, DirectionToPlayer(), tileSize);
                strategy.Execute(context, weapon);
                cooldownTimer = weapon.Cooldown;
            }
        }

        private void FixedUpdate()
        {
            if (stagger != null && stagger.IsStaggered)
            {
                return; // quem manda na velocidade agora é o Stagger
            }

            float speed = chaseSpeed * (armor != null ? armor.MoveSpeedMultiplier : 1f);
            rb.linearVelocity = moveDirection * speed;
        }

        /// <summary>
        /// Para onde andar: o próximo passo do mapa de Dijkstra da sala, que contorna
        /// paredes e buracos. Sem mapa (ou sem caminho até o jogador) cai na linha reta,
        /// que é o comportamento antigo.
        ///
        /// Só o MOVIMENTO usa o caminho — o ataque continua saindo na direção do jogador
        /// (DirectionToPlayer), senão o golpe sairia torto ao contornar uma quina.
        /// </summary>
        private Vector2 ChaseDirection()
        {
            if (pathfinder != null && pathfinder.TryGetDirection(transform.position, out Vector2 direction))
            {
                return direction;
            }

            return DirectionToPlayer();
        }

        private Vector2 DirectionToPlayer()
        {
            Vector2 direction = (Vector2)player.position - (Vector2)transform.position;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        }
    }
}
