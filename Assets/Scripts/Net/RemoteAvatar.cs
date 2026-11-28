using Fusion;
using UnityEngine;
using ProceduralHappy.Abilities;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Net
{
    /// <summary>
    /// A presença de um jogador na rede (modo Shared: cada cliente cria o seu e é dono dele).
    ///
    /// No computador do DONO ele só publica o estado do jogador de verdade — posição, sala,
    /// se morreu e quantas vezes — e fica invisível. Nos computadores dos ADVERSÁRIOS vira um corpo
    /// colorido com colisor e um Health "de fachada": qualquer golpe que o acerte é
    /// repassado pela rede ao dono, que aplica o dano no jogador real (com a armadura
    /// dele). Assim os ataques do jogo, que só sabem acertar um Health, funcionam em PvP
    /// sem saber que existe rede.
    /// </summary>
    public class RemoteAvatar : NetworkBehaviour
    {
        private static readonly Color[] Palette =
        {
            new Color(0.95f, 0.45f, 0.25f),
            new Color(0.35f, 0.85f, 0.45f),
            new Color(0.85f, 0.4f, 0.9f),
            new Color(0.95f, 0.85f, 0.3f),
        };

        [Networked] public Vector2 Position { get; set; }
        [Networked] public int RoomX { get; set; }
        [Networked] public int RoomY { get; set; }
        [Networked] public NetworkBool IsDead { get; set; }

        /// <summary>Quantas vezes este jogador morreu. O placar do adversário é isto.</summary>
        [Networked] public int Deaths { get; set; }

        private SpriteRenderer sprite;
        private Collider2D body;
        private Health localHealth;

        /// <summary>Só o dono chama: registra uma morte do jogador local.</summary>
        public void AddDeath() => Deaths++;

        public override void Spawned()
        {
            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = CombatSprites.ShadedCircle;
            sprite.color = Palette[Mathf.Abs(Object.StateAuthority.PlayerId) % Palette.Length];
            sprite.sortingOrder = 2;

            if (HasStateAuthority)
            {
                sprite.enabled = false; // o próprio jogador já se vê pelo objeto da cena
                return;
            }

            // trigger: os golpes e projéteis o acertam, mas ele não empurra ninguém — a
            // posição vem da rede, não da física
            gameObject.AddComponent<VisualOnly>();

            var circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = CharacterBody.Radius;
            body = circle;

            gameObject.AddComponent<Health>().DamageRedirect = ForwardDamage;
        }

        // --- animações de ataque ------------------------------------------------------
        // O golpe de verdade roda só no computador de quem atacou. Aqui a rede avisa os
        // OUTROS para desenharem o mesmo golpe — sem dano: quem causa dano é o atacante,
        // pelo avatar-fachada (ver ForwardDamage).

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RPC_ShowSwing(int kind, int variant, Vector2 facing, float tileSize, float release)
        {
            if (HasStateAuthority || sprite == null || !sprite.enabled)
            {
                return; // quem atacou já viu o golpe dele
            }

            WeaponDefinition weapon = WeaponCatalog.Get((WeaponKind)kind, (WeaponVariant)variant);
            var size = new Vector2(weapon.WidthTiles * tileSize, weapon.ReachTiles * tileSize);
            var color = new Color(weapon.Tint.r, weapon.Tint.g, weapon.Tint.b, 1f);

            WeaponSwing.Spawn(transform, facing, size, color, WeaponSwing.WindupFor(weapon), release,
                WeaponSwing.StyleFor(weapon));
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RPC_ShowShot(int kind, int variant, Vector3 position, Vector2 direction)
        {
            if (HasStateAuthority || sprite == null || !sprite.enabled)
            {
                return;
            }

            WeaponDefinition weapon = WeaponCatalog.Get((WeaponKind)kind, (WeaponVariant)variant);

            // dano 0: o projétil é só desenho, ver Projectile
            Projectile.Spawn(position, direction, weapon.ProjectileSpeed, weapon.ProjectileLifetime,
                0f, gameObject, weapon.Tint);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RPC_ShowSpecial(int kind, int variant, Vector2 aim, float tileSize)
        {
            if (HasStateAuthority || sprite == null || !sprite.enabled)
            {
                return;
            }

            // A habilidade inteira roda aqui, com o avatar no papel de quem a usou. Ele é
            // VisualOnly: os golpes dela não causam dano, só aparecem.
            WeaponDefinition weapon = WeaponCatalog.Get((WeaponKind)kind, (WeaponVariant)variant);
            var context = new AbilityContext(gameObject, this, aim, tileSize, weapon);
            AbilityCatalog.For(weapon).Execute(context);
        }

        private void ForwardDamage(float amount)
        {
            RPC_TakeDamage(amount);
        }

        /// <summary>Roda no computador do dono: aplica o golpe no jogador de verdade.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_TakeDamage(float amount)
        {
            if (FindLocalHealth() != null)
            {
                localHealth.TakeDamage(amount);
            }
        }

        private void Update()
        {
            if (sprite == null)
            {
                return;
            }

            if (HasStateAuthority)
            {
                PublishLocalPlayer();
            }
            else
            {
                FollowRemotePlayer();
            }
        }

        private Health FindLocalHealth()
        {
            if (localHealth == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                localHealth = found != null ? found.GetComponent<Health>() : null;
            }

            return localHealth;
        }

        private void PublishLocalPlayer()
        {
            Health health = FindLocalHealth();

            if (health == null)
            {
                return;
            }

            Position = health.transform.position;
            RoomX = NetSession.LocalRoom.x;
            RoomY = NetSession.LocalRoom.y;
            IsDead = health.IsDead;
        }

        private void FollowRemotePlayer()
        {
            // Vê-se quem está vivo e na mesma sala. Acertar é mais restrito: só na arena —
            // os lobbies são zona segura, mesmo que o adversário entre no seu.
            var room = new Vector2Int(RoomX, RoomY);
            bool present = !IsDead && room == NetSession.LocalRoom;
            sprite.enabled = present;
            body.enabled = present && room == NetSession.ArenaRoom;

            if (!present)
            {
                return;
            }

            // suaviza: a rede entrega a posição em passos, o quadro roda mais rápido
            Vector3 target = Position;
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-15f * Time.deltaTime));
        }
    }
}
