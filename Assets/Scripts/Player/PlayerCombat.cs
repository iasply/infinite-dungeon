using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
        private Camera mainCamera;

        /// <summary>Uma arma por forma, na ordem do enum — é o que as teclas 1/2/3 selecionam.</summary>
        private WeaponDefinition[] loadout;
        private WeaponKind currentKind = WeaponKind.Sword;
        private float cooldownTimer;

        public WeaponDefinition CurrentWeapon => loadout[(int)currentKind];

        public IReadOnlyList<WeaponDefinition> Loadout => loadout;

        public event Action<WeaponDefinition> WeaponChanged;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            stamina = GetComponent<Stamina>();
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
            HandleWeaponSwitch();

            cooldownTimer -= Time.deltaTime;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && cooldownTimer <= 0f)
            {
                Attack();
            }
        }

        /// <summary>
        /// Monta o set da partida a partir do ARSENAL, sem sorteio nenhum: o jogador leva
        /// o que escolheu no menu, e o que ele não escolheu vem do que ele tem.
        /// Sortear aqui tornaria a coleção decorativa.
        /// </summary>
        private void BuildLoadout()
        {
            var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
            loadout = new WeaponDefinition[kinds.Length];

            foreach (WeaponKind kind in kinds)
            {
                loadout[(int)kind] = WeaponLoadout.ForBattle(kind);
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

        /// <summary>A arma que o jogador tem daquela forma — não precisa estar equipada.</summary>
        public WeaponDefinition GetWeapon(WeaponKind kind) => loadout[(int)kind];

        /// <summary>
        /// Põe <paramref name="incoming"/> no slot da forma dela e devolve a que estava
        /// lá — é uma troca, não um ganho: quem pegou a arma do inimigo deixou a sua no
        /// lugar, e pode voltar e pegar de volta.
        ///
        /// Já equipa a arma nova. Sem isso, apertar E não teria nenhum retorno visível
        /// quando o slot trocado não fosse o que está na mão.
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
                HitArea(weapon, controller.FacingDirection);
            }

            cooldownTimer = weapon.Cooldown;
        }

        private void FireProjectile(WeaponDefinition weapon, Vector2 direction)
        {
            Vector3 spawnPos = transform.position + (Vector3)direction * (tileSize * 0.5f);

            Projectile.Spawn(spawnPos, direction, weapon.ProjectileSpeed, weapon.ProjectileLifetime,
                weapon.Damage, gameObject, projectileColor);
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

        private void HitArea(WeaponDefinition weapon, Vector2Int facing)
        {
            Vector2 facingVector = facing == Vector2Int.zero ? Vector2.down : ((Vector2)facing).normalized;

            float sizeAlongFacing = weapon.ReachTiles * tileSize;
            float sizeAcross = weapon.WidthTiles * tileSize;

            Vector2 center = (Vector2)transform.position + facingVector * (sizeAlongFacing * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, facingVector);
            var boxSize = new Vector2(sizeAcross, sizeAlongFacing);

            // o martelo atordoa e a espada arremessa; a arma carrega os dois números
            var impact = new MeleeAttack.Impact(weapon.StunSeconds, weapon.KnockbackForce);
            MeleeAttack.HitBox(center, boxSize, angle, weapon.Damage, gameObject, impact);

            var flashColor = new Color(weapon.Tint.r, weapon.Tint.g, weapon.Tint.b, 0.55f);
            AttackFlash.Spawn(center, boxSize, angle, flashColor, flashDuration);
        }
    }
}
