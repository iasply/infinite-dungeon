using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Abilities;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Player
{
    /// <summary>
    /// O jogador carrega uma arma de cada forma (teclas 1/2/3) e ataca com o botão
    /// esquerdo do mouse, virando para onde mirou. Cada ataque consome estamina; sem
    /// estamina suficiente, o ataque é negado.
    ///
    /// A VARIAÇÃO de cada uma das três é sorteada no começo da partida: numa run o seu
    /// golpe em área pode ser o rápido e barato, na outra o pesado e caro. Os números
    /// saem do <see cref="WeaponCatalog"/>, o mesmo que arma os inimigos.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health), typeof(Stamina))]
    [RequireComponent(typeof(PlayerHUD), typeof(Interactor))]
    public class PlayerCombat : MonoBehaviour, IWeaponHolder
    {
        [Header("Geral")]
        [SerializeField] private float tileSize = 1f;
        [SerializeField] private float flashDuration = 0.15f;
        [SerializeField] private Color projectileColor = new Color(1f, 0.85f, 0.2f);

        private PlayerController controller;
        private Stamina stamina;
        private Adrenaline adrenaline;
        private Camera mainCamera;

        /// <summary>Uma arma por forma, na ordem do enum — é o que as teclas 1/2/3 selecionam.</summary>
        private WeaponDefinition[] loadout;
        private WeaponKind currentKind = WeaponKind.Sword;
        private float cooldownTimer;

        /// <summary>A arma na mão. Null quando o espaço selecionado está vazio.</summary>
        public WeaponDefinition CurrentWeapon => loadout[(int)currentKind];

        /// <summary>Qual espaço está selecionado — vale mesmo quando ele está vazio.</summary>
        public WeaponKind CurrentKind => currentKind;

        /// <summary>Uma entrada por forma, na ordem do enum. Entradas null são espaços vazios.</summary>
        public IReadOnlyList<WeaponDefinition> Loadout => loadout;

        public event Action<WeaponDefinition> WeaponChanged;

        /// <summary>
        /// Um golpe corpo a corpo começou, virado para a direção dada. Existe para o online:
        /// o adversário não roda este código, então a rede avisa e ele só DESENHA o golpe.
        /// </summary>
        public event Action<WeaponDefinition, Vector2> SwingStarted;

        /// <summary>Um projétil saiu, da posição dada e na direção dada. Mesmo uso do SwingStarted.</summary>
        public event Action<WeaponDefinition, Vector3, Vector2> ProjectileFired;

        /// <summary>A habilidade especial foi disparada na direção dada. Mesmo uso dos outros dois.</summary>
        public event Action<WeaponDefinition, Vector2> SpecialUsed;

        public float TileSize => tileSize;
        public float SwingFlashDuration => flashDuration;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            stamina = GetComponent<Stamina>();
            adrenaline = GetComponent<Adrenaline>();
            mainCamera = Camera.main;

            // Uma chamada explícita, e não escondida dentro de um getter: entrar numa fase
            // sem equipamento não é estado válido, e este é o ponto onde a fase começa.
            WeaponVault.EnsureStartingKit();
            ArmorVault.EnsureStartingKit();

            BuildLoadout();

            // A armadura vem do arsenal como as armas. Aqui e nao no Armor porque o
            // Armor e generico: o inimigo tambem usa ele, e nao tem arsenal nenhum.
            var worn = GetComponent<Armor>();
            if (worn != null)
            {
                worn.Equip(ArmorVault.Chosen);
            }
        }

        private void Start()
        {
            // Start e não Awake: a HUD se inscreve no WeaponChanged durante o Awake dela,
            // e a ordem entre componentes do mesmo GameObject não é garantida.
            WeaponChanged?.Invoke(CurrentWeapon);
        }

        private void Update()
        {
            if (ProceduralHappy.Game.PauseMenu.IsPaused)
            {
                return;
            }

            HandleWeaponSwitch();

            cooldownTimer -= Time.deltaTime;

            if (Mouse.current == null)
            {
                return;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame && cooldownTimer <= 0f)
            {
                Attack();
            }
            else if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                UseSpecial();
            }
        }

        /// <summary>
        /// A habilidade especial da arma na mão, no botão direito. Custa a barra de
        /// adrenalina INTEIRA e ignora a estamina e a recarga do ataque comum: ela não é um
        /// segundo ataque, é o que a barra cheia comprou.
        /// </summary>
        private void UseSpecial()
        {
            WeaponDefinition weapon = CurrentWeapon;

            if (weapon == null || adrenaline == null || !adrenaline.TryConsume())
            {
                return;
            }

            Vector2 aim = GetMouseAimDirection();
            controller.FaceTowards(aim);

            var context = new AbilityContext(gameObject, this, aim, tileSize, weapon);
            AbilityCatalog.For(weapon).Execute(context);
            SpecialUsed?.Invoke(weapon, aim);
        }

        /// <summary>
        /// Monta o set da partida a partir do ARSENAL, sem sorteio nenhum: o jogador leva
        /// o que escolheu no menu, e o que ele não escolheu vem do que ele tem.
        /// Sortear aqui tornaria a coleção decorativa.
        ///
        /// Um espaço pode vir VAZIO (null) — é o jogador tendo deixado lugar de propósito
        /// para encher com o que achar no chão durante o andar.
        /// </summary>
        /// <summary>
        /// Relê o set e a armadura do arsenal sem recriar o jogador. É o que o lobby do PvP
        /// usa: o jogador mexe no arsenal com a partida em andamento e volta para a luta
        /// com o equipamento novo.
        /// </summary>
        public void ReloadLoadout()
        {
            BuildLoadout();

            var worn = GetComponent<Armor>();
            if (worn != null)
            {
                worn.Equip(ArmorVault.Chosen);
            }

            WeaponChanged?.Invoke(CurrentWeapon);
        }

        private void BuildLoadout()
        {
            var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
            loadout = new WeaponDefinition[kinds.Length];

            foreach (WeaponKind kind in kinds)
            {
                loadout[(int)kind] = WeaponLoadout.ForBattle(kind);
            }

            // Começar num espaço vazio faria o clique não responder logo de cara, como se
            // o ataque estivesse quebrado. Começa na primeira arma que existir.
            if (loadout[(int)currentKind] == null)
            {
                foreach (WeaponKind kind in kinds)
                {
                    if (loadout[(int)kind] != null)
                    {
                        currentKind = kind;
                        break;
                    }
                }
            }
        }

        private void HandleWeaponSwitch()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame) SelectWeapon(WeaponKind.Bow);
            if (keyboard.digit2Key.wasPressedThisFrame) SelectWeapon(WeaponKind.Hammer);
            if (keyboard.digit3Key.wasPressedThisFrame) SelectWeapon(WeaponKind.Sword);
        }

        /// <summary>
        /// A arma que o jogador tem daquela forma — não precisa estar equipada.
        /// Null quando aquele espaço está vazio.
        /// </summary>
        public WeaponDefinition GetWeapon(WeaponKind kind) => loadout[(int)kind];

        /// <summary>
        /// Põe <paramref name="incoming"/> no espaço da forma dela e devolve a que estava
        /// lá — é uma troca, não um ganho: quem pegou a arma do inimigo deixou a sua no
        /// lugar, e pode voltar e pegar de volta.
        ///
        /// Devolve null quando o espaço estava VAZIO: nesse caso não houve troca, o
        /// jogador só encheu o lugar que tinha deixado aberto — e nada fica no chão.
        ///
        /// Já equipa a arma nova. Sem isso, apertar E não teria nenhum retorno visível
        /// quando o espaço preenchido não fosse o que está na mão.
        /// </summary>
        public WeaponDefinition SwapWeapon(WeaponDefinition incoming)
        {
            int slot = (int)incoming.Kind;

            WeaponDefinition outgoing = loadout[slot];
            loadout[slot] = incoming;

            currentKind = incoming.Kind;
            WeaponChanged?.Invoke(CurrentWeapon);

            return outgoing;
        }

        private void SelectWeapon(WeaponKind kind)
        {
            if (kind == currentKind)
            {
                return;
            }

            currentKind = kind;
            WeaponChanged?.Invoke(CurrentWeapon);
        }

        private void Attack()
        {
            // O clique manda: o personagem vira para o mouse antes de qualquer outra coisa,
            // então o golpe corpo a corpo sai para onde se está mirando e não para onde se
            // estava andando. Vira mesmo sem estamina — virar não é o ataque, e não
            // responder ao clique parece travamento.
            Vector2 aim = GetMouseAimDirection();
            controller.FaceTowards(aim);

            WeaponDefinition weapon = CurrentWeapon;

            if (weapon == null)
            {
                return; // espaço vazio: vira para o mouse, mas não há com o que golpear
            }

            if (!stamina.TrySpend(weapon.StaminaCost))
            {
                return;
            }

            if (weapon.IsRanged)
            {
                // o projétil sai no ângulo exato do mouse, sem travar na cardeal
                FireProjectile(weapon, aim);
            }
            else
            {
                StartCoroutine(Swing(weapon, controller.FacingDirection));
            }

            cooldownTimer = weapon.Cooldown;
        }

        /// <summary>Metade pra cada lado da mira = meia lua inteira (180°) na frente.</summary>
        private const float SwordArcHalfAngle = 90f;

        /// <summary>
        /// O golpe corpo a corpo: prepara, e SÓ ENTÃO dói. A direção é travada no momento
        /// do clique — você se compromete com um lado —, mas o centro é recalculado na
        /// hora de acertar, porque o golpe sai de onde o corpo está, não de onde estava.
        ///
        /// A preparação é a diferença entre martelo e espada ser sentida: os dois já
        /// tinham cadências muito diferentes, mas o golpe saía no mesmo instante nos dois.
        /// </summary>
        private IEnumerator Swing(WeaponDefinition weapon, Vector2Int facing)
        {
            Vector2 facingVector = facing == Vector2Int.zero ? Vector2.down : ((Vector2)facing).normalized;

            float windup = WeaponSwing.WindupFor(weapon);
            WeaponSwing.Style style = WeaponSwing.StyleFor(weapon);
            var swingSize = new Vector2(weapon.WidthTiles * tileSize, weapon.ReachTiles * tileSize);
            var swingColor = new Color(weapon.Tint.r, weapon.Tint.g, weapon.Tint.b, 1f);

            WeaponSwing.Spawn(transform, facingVector, swingSize, swingColor, windup, flashDuration, style);
            SwingStarted?.Invoke(weapon, facingVector);

            if (windup > 0f)
            {
                yield return new WaitForSeconds(windup);
            }

            HitArea(weapon, facingVector, style);
        }

        private void FireProjectile(WeaponDefinition weapon, Vector2 direction)
        {
            Vector3 spawnPos = transform.position + (Vector3)direction * (tileSize * 0.5f);

            Projectile.Spawn(spawnPos, direction, weapon.ProjectileSpeed, weapon.ProjectileLifetime,
                weapon.Damage, gameObject, projectileColor);
            ProjectileFired?.Invoke(weapon, spawnPos, direction);
        }

        private Vector2 GetMouseAimDirection()
        {
            if (mainCamera == null || Mouse.current == null)
            {
                return controller.FacingDirection;
            }

            Vector2 screenPos = Mouse.current.position.ReadValue();
            float distanceToPlane = -mainCamera.transform.position.z;
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceToPlane));

            Vector2 direction = (Vector2)worldPos - (Vector2)transform.position;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : (Vector2)controller.FacingDirection;
        }

        /// <summary>
        /// O instante em que o golpe dói. Já não desenha nada: o desenho é do
        /// <see cref="WeaponSwing"/>, que começou antes daqui, e o que aparece na hora do
        /// contato é o <see cref="Impact"/>, disparado de dentro do MeleeAttack para cada
        /// alvo que foi de fato acertado.
        /// </summary>
        private void HitArea(WeaponDefinition weapon, Vector2 facingVector, WeaponSwing.Style style)
        {
            // o martelo atordoa e a espada arremessa; a arma carrega os dois números
            var impact = new MeleeAttack.Impact(weapon.StunSeconds, weapon.KnockbackForce);

            if (style == WeaponSwing.Style.Arc)
            {
                // Centrada no jogador, e não deslocada pra frente: a meia lua É o alcance
                // inteiro de um lado, não uma caixa que começa depois dele.
                float radius = weapon.ReachTiles * tileSize;
                MeleeAttack.HitArc((Vector2)transform.position, radius, facingVector, SwordArcHalfAngle,
                    weapon.Damage, gameObject, impact, weapon.Tint);
                return;
            }

            float sizeAlongFacing = weapon.ReachTiles * tileSize;
            float sizeAcross = weapon.WidthTiles * tileSize;

            Vector2 center = (Vector2)transform.position + facingVector * (sizeAlongFacing * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, facingVector);
            var boxSize = new Vector2(sizeAcross, sizeAlongFacing);

            MeleeAttack.HitBox(center, boxSize, angle, weapon.Damage, gameObject, impact, weapon.Tint);
        }
    }
}
