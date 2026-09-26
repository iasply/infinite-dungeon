using UnityEngine;
using ProceduralHappy.Abilities;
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
        [Tooltip("Em blocos. Quem atira enxerga (e atira) até aqui, ou até onde a flecha dele alcança — o que for menor.")]
        [SerializeField] private float detectionRange = 13f;

        private static readonly BoxHitStrategy BoxHit = new BoxHitStrategy();
        private static readonly ProjectileStrategy Ranged = new ProjectileStrategy();

        private Stamina stamina;
        private Rigidbody2D rb;
        private Transform player;
        private RoomPathfinder pathfinder;
        private Armor armor;
        private Stagger stagger;
        private Adrenaline adrenaline;
        private EnemyLunge lunge;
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

        /// <summary>
        /// O perfil de chefe, quando este inimigo é um. Null para os comuns — e é a
        /// ausência dele, e não um booleano à parte, que diz "este é um inimigo qualquer".
        /// </summary>
        public BossDefinition Boss { get; set; }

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
            adrenaline = GetComponent<Adrenaline>();
            lunge = GetComponent<EnemyLunge>();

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

            // Aqui e não no Awake: a arma só é entregue DEPOIS do AddComponent, e é ela que
            // diz quantos impulsos a arrancada dele dá.
            if (lunge != null)
            {
                lunge.Target = player;
                lunge.Bursts = EnemyArsenal.LungeBursts(weapon);
            }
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

            moveDirection = DecideMovement(strategy, distance, engageRange);

            // Arrancada em andamento (o aviso ou o impulso): o corpo é dela e o golpe
            // espera. Um ataque saindo no meio do impulso seria a investida do martelo, que
            // é outra coisa — esta aqui só encurta a distância, quem machuca é o golpe que
            // vem depois de ela terminar.
            if (lunge != null && lunge.IsBusy)
            {
                moveDirection = Vector2.zero;
                return;
            }

            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer > 0f || distance > engageRange)
            {
                return;
            }

            // A habilidade tem prioridade sobre o golpe comum: se a barra encheu, é ela que
            // sai. Do contrário o inimigo guardaria a barra cheia para sempre, atacando
            // normalmente, e o jogador nunca veria a habilidade do outro lado.
            if (TryUseSpecial())
            {
                return;
            }

            if (stamina.TrySpend(weapon.StaminaCost))
            {
                var context = new EnemyAttackContext(gameObject, this, transform.position, DirectionToPlayer(), tileSize);
                strategy.Execute(context, weapon);
                cooldownTimer = weapon.Cooldown;
            }
        }

        /// <summary>
        /// Para onde o corpo vai neste quadro.
        ///
        /// O recuo (só os chefes têm) vem ANTES da perseguição: um chefe de arco que
        /// avança até o alcance e para vira um alvo parado. Recuando, ele obriga o jogador
        /// a atravessar a sala sob flechas — que é a luta que a arma dele deveria dar.
        /// </summary>
        private Vector2 DecideMovement(IEnemyAttackStrategy strategy, float distance, float engageRange)
        {
            if (Boss != null && Boss.RetreatTiles > 0f && distance < Boss.RetreatTiles * tileSize)
            {
                return -DirectionToPlayer();
            }

            if (!strategy.ChasesPlayer || distance <= engageRange)
            {
                return Vector2.zero;
            }

            // Só quem bate de perto arranca, e só aqui: ele já decidiu ir atrás do jogador
            // e está longe demais para acertá-lo. Quem atira não precisa disso — a arma
            // dele já alcança a sala inteira, e fechar a distância seria jogar contra a
            // própria arma. Se é a hora ou não, quem decide é o componente.
            if (lunge != null && !weapon.IsRanged)
            {
                lunge.TryStart(DirectionToPlayer(), distance, tileSize);
            }

            return ChaseDirection();
        }

        /// <summary>
        /// Dispara a especial da arma dele, se a barra estiver cheia. É o MESMO catálogo do
        /// jogador — um inimigo de martelo investe igual, e é isso que ensina o jogador o
        /// que a habilidade faz antes de ele próprio usá-la.
        ///
        /// A recarga fica maior que a do golpe comum de propósito: a habilidade é grande e
        /// emendá-la num ataque logo em seguida não daria tempo de reagir.
        /// </summary>
        private bool TryUseSpecial()
        {
            if (adrenaline == null || !adrenaline.TryConsume())
            {
                return false;
            }

            var context = new AbilityContext(gameObject, this, DirectionToPlayer(), tileSize, weapon);

            // Só o chefe sorteia entre dois golpes especiais — o comum sempre usa o mesmo,
            // que já é rápido de resolver e não precisa de variedade.
            ISpecialAbility ability = Boss != null
                ? BossMoveset.Random(weapon.Kind)
                : AbilityCatalog.For(weapon);

            ability.Execute(context);

            cooldownTimer = weapon.Cooldown * 2f;
            return true;
        }

        /// <summary>
        /// True enquanto uma habilidade especial está empurrando o Rigidbody por conta
        /// própria (o dash da espada, a investida do martelo) — mesmo motivo do
        /// <see cref="Player.PlayerController.AbilityControl"/>: sem isto, este FixedUpdate
        /// reescrevia a velocidade pra direção de perseguição no passo físico seguinte, e a
        /// habilidade perdia a disputa quase sempre.
        /// </summary>
        public bool AbilityControl { get; set; }

        private void FixedUpdate()
        {
            if (AbilityControl)
            {
                return; // uma habilidade está no comando do corpo agora
            }

            if (stagger != null && stagger.IsStaggered)
            {
                return; // quem manda na velocidade agora é o Stagger
            }

            if (lunge != null && lunge.IsBusy)
            {
                return; // ...e agora é a arrancada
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
