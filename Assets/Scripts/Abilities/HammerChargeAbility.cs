using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// MARTELO — Investida. Avança em disparada e desaba com uma pancada enorme na área
    /// à frente, atordoando tudo que sobrar de pé.
    ///
    /// O martelo bate forte mas chega devagar, e todo mundo simplesmente anda para trás:
    /// é 1,5s entre golpes contra um inimigo que recua. A investida resolve o "chegar" —
    /// ela transforma a maior fraqueza da arma no começo do golpe.
    /// </summary>
    public class HammerChargeAbility : ISpecialAbility
    {
        private const float TelegraphSeconds = 0.14f;
        private const float ChargeSpeed = 17f;
        private const float ChargeDuration = 0.22f;
        private const float WindupAfterCharge = 0.12f;

        private const float DamageMultiplier = 2.6f;
        private const float AreaTiles = 5f;
        private const float StunSeconds = 1.6f;
        private const float Knockback = 9f;

        public string DisplayName => "Investida";

        public void Execute(in AbilityContext context)
        {
            // A corrotina roda em quem usou: se ele morrer no meio da investida, ela morre
            // junto — um golpe que sai depois do dono ter caído não faria sentido.
            context.Runner.StartCoroutine(Charge(context.User, context.Aim, context.TileSize, context.Weapon));
        }

        private static IEnumerator Charge(GameObject user, Vector2 aim, float tileSize, WeaponDefinition weapon)
        {
            var body = user.GetComponent<Rigidbody2D>();
            var sprite = user.GetComponent<SpriteRenderer>();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            // Anel carregando antes de sair — sem isto, o único aviso era o personagem
            // parado por um instante, fácil de não notar no meio da luta.
            yield return AbilityMotion.ChargeGlow(user, weapon.Tint, TelegraphSeconds);

            if (user == null)
            {
                yield break;
            }

            // Sem isto, o FixedUpdate do PlayerController/EnemyCombat reescreve a
            // velocidade pro que as teclas (ou a perseguição) dizem no passo físico
            // seguinte, e a investida não sai do lugar — ver AbilityMotion.
            AbilityMotion.Lock(user);

            // O colisor do inimigo é sólido — sem desligar isso, a investida trombava no
            // primeiro corpo no caminho e morria ali, exatamente o problema que ela existe
            // pra resolver ("chegar perto"). Parede continua bloqueando normalmente.
            AbilityMotion.SetIgnoreEnemyCollisions(user, true);

            float elapsed = 0f;
            float trail = 0f;

            while (elapsed < ChargeDuration)
            {
                elapsed += Time.deltaTime;

                if (body != null)
                {
                    // Escrito todo frame, e não um impulso único: um AddForce seria freado
                    // pelo primeiro inimigo no caminho e a investida morreria no lugar.
                    body.linearVelocity = aim * ChargeSpeed;
                }

                trail -= Time.deltaTime;
                if (trail <= 0f)
                {
                    trail = 0.03f;
                    Afterimage.Spawn(sprite, 0.25f, 0.5f);
                }

                yield return null;
            }

            AbilityMotion.Unlock(user);

            if (user == null)
            {
                yield break;
            }

            AbilityMotion.SetIgnoreEnemyCollisions(user, false);

            if (body != null)
            {
                body.linearVelocity = Vector2.zero; // trava para a pancada sair de pé firme
            }

            float reach = AreaTiles * tileSize;
            Vector2 center = (Vector2)user.transform.position + aim * (reach * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, aim);
            var boxSize = new Vector2(reach, reach);

            // O golpe é anunciado antes de doer, como o martelo comum: é o intervalo em
            // que dá para sair de baixo.
            WeaponSwing.Spawn(user.transform, aim, boxSize, weapon.Tint,
                WindupAfterCharge, 0.22f, WeaponSwing.Style.Slam);

            yield return new WaitForSeconds(WindupAfterCharge);

            if (user == null)
            {
                yield break;
            }

            // Recalculado: a investida terminou noutro lugar, e o colisor pode ter
            // empurrado o corpo mais um pouco durante a preparação.
            center = (Vector2)user.transform.position + aim * (reach * 0.5f);

            var impact = new MeleeAttack.Impact(StunSeconds, Knockback);
            MeleeAttack.HitBox(center, boxSize, angle, weapon.Damage * DamageMultiplier,
                user, impact, weapon.Tint);

            // Estouro garantido no ponto da pancada, mesmo que ninguém esteja lá pra levar
            // o golpe — antes só existia efeito nenhum se a área batesse vazia.
            ImpactBurst.Spawn(center, weapon.Tint, 1f, big: true);

            if (!VisualOnly.Is(user))
            {
                CameraShake.Play(1f);
                HitStop.Play(1f);
            }
        }
    }
}
