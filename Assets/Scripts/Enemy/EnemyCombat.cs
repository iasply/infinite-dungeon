using UnityEngine;
using ProceduralHappy.Abilities;
using ProceduralHappy.Combat;
using ProceduralHappy.Player;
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

        // O que ele sabe sobre o jogador: para onde ele anda e se está num dash.
        private Rigidbody2D playerBody;
        private PlayerController playerController;
        private bool playerWasDashing;
        private float dashReactionAt = -1f;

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

            if (playerObject != null)
            {
                playerBody = playerObject.GetComponent<Rigidbody2D>();
                playerController = playerObject.GetComponent<PlayerController>();
            }

            // o inimigo é filho do RoomRuntime, que é quem monta o mapa de custo da sala
            pathfinder = GetComponentInParent<RoomPathfinder>();

            // Aqui e não no Awake: a arma só é entregue DEPOIS do AddComponent, e é ela que
            // diz quantos impulsos a arrancada dele dá.
            if (lunge != null)
            {
                lunge.Target = player;
                lunge.Bursts = EnemyArsenal.LungeBursts(weapon);
                lunge.Predict = PredictPlayerPosition;

                if (Boss != null)
                {
                    // O chefe fecha a distância mais vezes, e sempre com pelo menos dois impulsos.
                    lunge.IntervalScale = Game.Cheats.BossLunge.Value;
                    lunge.Bursts = Mathf.Max(2, lunge.Bursts);
                }
            }

            if (Boss != null)
            {
                health = GetComponent<Health>();
                if (health != null)
                {
                    health.Changed += OnBossHealthChanged;
                }
            }
        }

        private Health health;
        private bool enraged;

        /// <summary>Aceleração da fúria: 1 até o chefe cruzar o limite de vida, depois o valor do menu de cheats.</summary>
        private float Boost => enraged ? Game.Cheats.EnrageBoost.Value : 1f;

        /// <summary>
        /// Fúria: ao cair abaixo do limite de vida o chefe passa a andar, golpear, arrancar e
        /// carregar a adrenalina mais depressa. É o que impede a luta de ser a mesma do
        /// começo ao fim — a segunda metade tem que pedir mais do jogador que a primeira.
        /// </summary>
        private void OnBossHealthChanged(float current, float max)
        {
            float threshold = Game.Cheats.EnrageHealth.Value;
            if (enraged || threshold <= 0f || current <= 0f || max <= 0f || current / max > threshold)
            {
                return;
            }

            enraged = true;

            float boost = Game.Cheats.EnrageBoost.Value;

            if (adrenaline != null)
            {
                adrenaline.ChargeMultiplier *= boost;
            }

            if (lunge != null)
            {
                lunge.IntervalScale /= boost;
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

            ReactToPlayerDash();

            IEnemyAttackStrategy strategy = Strategy;
            float distance = Vector2.Distance(transform.position, player.position);
            float engageRange = strategy.GetEngageRange(weapon, tileSize, Game.Cheats.SightRange.Value);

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
                // Quem atira de longe mira onde o jogador VAI estar quando a flecha chegar;
                // o golpe de perto sai direto nele, senão a meia lua sairia torta.
                Vector2 aim = weapon.IsRanged ? ArrowAimDirection(distance) : DirectionToPlayer();
                var context = new EnemyAttackContext(gameObject, this, transform.position, aim, tileSize);
                strategy.Execute(context, weapon);
                cooldownTimer = weapon.Cooldown / Boost;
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
                Vector2 lungeAim = PredictPlayerPosition(EnemyLunge.LeadTime(distance)) - (Vector2)transform.position;
                lunge.TryStart(lungeAim.sqrMagnitude > 0.0001f ? lungeAim : DirectionToPlayer(), distance, tileSize);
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

            cooldownTimer = weapon.Cooldown * 2f / Boost;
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

            float speed = chaseSpeed * Boost * (Boss != null ? Game.Cheats.BossSpeed.Value : 1f)
                          * (armor != null ? armor.MoveSpeedMultiplier : 1f);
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

        /// <summary>
        /// Onde o jogador estará daqui a <paramref name="seconds"/>. Em dash, ele sabe que o
        /// impulso é curto e para de projetar quando acaba (o dash dura 0,15s; projetar além
        /// mandaria o tiro para o outro lado da sala). Andando, projeta a velocidade atual.
        /// </summary>
        private Vector2 PredictPlayerPosition(float seconds)
        {
            Vector2 position = player.position;
            if (playerBody == null)
            {
                return position;
            }

            Vector2 velocity = playerBody.linearVelocity;
            bool dashing = playerController != null && playerController.IsDashing;
            float horizon = Mathf.Min(seconds, Game.Cheats.AimLeadMax.Value);

            if (dashing)
            {
                // o dash em curso até o fim, e depois ele para (ou volta a andar devagar)
                float dashLeft = Mathf.Min(horizon, playerController.DashRemaining);
                return position + velocity * (dashLeft * Game.Cheats.AimLead.Value);
            }

            return position + velocity * (horizon * Game.Cheats.AimLead.Value);
        }

        private Vector2 ArrowAimDirection(float distance)
        {
            float flight = weapon.ProjectileSpeed > 0.01f ? distance / weapon.ProjectileSpeed : 0f;
            Vector2 toPoint = PredictPlayerPosition(flight) - (Vector2)transform.position;
            return toPoint.sqrMagnitude > 0.0001f ? toPoint.normalized : DirectionToPlayer();
        }

        /// <summary>
        /// Consciência do dash do jogador. O dash gasta fôlego e deixa o jogador sem a
        /// esquiva por um instante — quando ele ACABA, quem estiver perto reage depois de
        /// um tempinho (sorteado) e fecha: a recarga do golpe cai e a arrancada fica
        /// pronta. Dar dash passa a ter um custo de posição, não só de estamina.
        /// </summary>
        private void ReactToPlayerDash()
        {
            if (playerController == null)
            {
                return;
            }

            bool dashing = playerController.IsDashing;

            if (playerWasDashing && !dashing)
            {
                float distance = Vector2.Distance(transform.position, player.position);
                if (distance <= Game.Cheats.DashPunishRange.Value * tileSize)
                {
                    dashReactionAt = Time.time + Random.Range(Mathf.Min(0.05f, Game.Cheats.DashReaction.Value), Game.Cheats.DashReaction.Value);
                }
            }

            playerWasDashing = dashing;

            if (dashReactionAt > 0f && Time.time >= dashReactionAt)
            {
                dashReactionAt = -1f;
                cooldownTimer = Mathf.Min(cooldownTimer, 0.15f);

                if (lunge != null && !weapon.IsRanged)
                {
                    lunge.Punish();
                }
            }
        }

        private Vector2 DirectionToPlayer()
        {
            Vector2 direction = (Vector2)player.position - (Vector2)transform.position;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        }
    }
}
