using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ESPADA (só o chefe) — Investida do Duelista. Um átimo de preparação e ele atravessa
    /// o espaço até o jogador num impulso, fechando com um golpe forte assim que chega.
    ///
    /// O Duelista já tem o Rodopio, que só faz sentido com o jogador JÁ perto — ele pune
    /// quem tentou cercá-lo. Esta é a resposta pro outro lado: quem manteve distância dele.
    /// Sem ela, kitar um espadachim que só bate a 3 blocos era simplesmente a resposta
    /// certa; com ela, distância vira uma aposta, não uma solução.
    /// </summary>
    public class DuelistLungeAbility : ISpecialAbility
    {
        private const float TelegraphSeconds = 0.18f;
        private const float LungeSpeed = 20f;
        private const float LungeDuration = 0.28f;

        private const float DamageMultiplier = 1.6f;
        private const float ReachTiles = 1.4f;
        private const float WidthTiles = 1.6f;
        private const float Knockback = 10f;

        public string DisplayName => "Investida do Duelista";

        public void Execute(in AbilityContext context)
        {
            context.Runner.StartCoroutine(Lunge(context.User, context.Aim, context.TileSize, context.Weapon));
        }

        private static IEnumerator Lunge(GameObject user, Vector2 aim, float tileSize, WeaponDefinition weapon)
        {
            var body = user.GetComponent<Rigidbody2D>();
            var sprite = user.GetComponent<SpriteRenderer>();

            // Trava o corpo por um instante antes de sair — é a leitura, a mesma função do
            // aviso da arrancada comum, só que mais curta: o jogador já reconhece o gesto.
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            yield return new WaitForSeconds(TelegraphSeconds);

            if (user == null)
            {
                yield break;
            }

            float elapsed = 0f;
            float trail = 0f;

            while (elapsed < LungeDuration)
            {
                elapsed += Time.deltaTime;

                if (body != null)
                {
                    body.linearVelocity = aim * LungeSpeed;
                }

                trail -= Time.deltaTime;
                if (trail <= 0f)
                {
                    trail = 0.025f;
                    Afterimage.Spawn(sprite, 0.2f, 0.55f);
                }

                yield return null;
            }

            if (user == null)
            {
                yield break;
            }

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            var boxSize = new Vector2(WidthTiles * tileSize, ReachTiles * tileSize);
            Vector2 center = (Vector2)user.transform.position + aim * (boxSize.y * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, aim);

            WeaponSwing.Spawn(user.transform, aim, boxSize, weapon.Tint, 0f, 0.12f, WeaponSwing.Style.Sweep);

            var impact = new MeleeAttack.Impact(0f, Knockback);
            MeleeAttack.HitBox(center, boxSize, angle, weapon.Damage * DamageMultiplier, user, impact, weapon.Tint);

            CameraShake.Play(0.75f);
        }
    }
}
