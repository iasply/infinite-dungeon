using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ESPADA — Rodopio. Gira em volta de si mesmo por alguns golpes, acertando os 360° e
    /// empurrando tudo para longe.
    ///
    /// A escolha vem da fraqueza da arma, e não da força dela. A espada é rápida, barata e
    /// tem 3 blocos de alcance, mas só UM de largura: ela é ótima contra quem está na
    /// frente e péssima contra quem a cercou — e como ela puxa o jogador para o meio da
    /// briga, ser cercado é o desfecho normal de usá-la.
    ///
    /// O rodopio é a resposta a esse desfecho: cobre o único ângulo que a espada não cobre
    /// e usa o arremesso que ela já tem para abrir espaço. Uma habilidade que faz o que a
    /// arma já fazia (um golpe frontal mais forte) não mudaria nenhuma decisão.
    /// </summary>
    public class WhirlwindAbility : ISpecialAbility
    {
        private const int Spins = 3;
        private const float SpinInterval = 0.13f;
        private const float DamageMultiplier = 0.9f;
        private const float ReachTiles = 2.6f;

        /// <summary>Largura da lâmina. Mais larga que a espada comum para as 3 voltas fecharem o círculo.</summary>
        private const float WidthTiles = 1.7f;

        private const float Knockback = 8f;

        public string DisplayName => "Rodopio";

        public void Execute(in AbilityContext context)
        {
            context.Runner.StartCoroutine(Spin(context.User, context.Aim, context.TileSize, context.Weapon));
        }

        /// <summary>
        /// Três golpes a 120° um do outro, começando NA MIRA. O giro fecha os 360°, mas
        /// começa onde o jogador apontou — quem clicou num inimigo específico acerta ele
        /// primeiro, e não no terceiro tempo.
        ///
        /// Cada volta é uma lâmina de verdade, e não uma caixa quadrada gigante centrada
        /// no personagem: a caixa acertava igual, mas não tinha direção nenhuma para
        /// desenhar, então o rodopio parecia não responder ao mouse.
        /// </summary>
        private static IEnumerator Spin(GameObject user, Vector2 aim, float tileSize, WeaponDefinition weapon)
        {
            float reach = ReachTiles * tileSize;
            float damage = weapon.Damage * DamageMultiplier;
            var boxSize = new Vector2(WidthTiles * tileSize, reach);

            for (int i = 0; i < Spins; i++)
            {
                Vector2 direction = Rotate(aim, i * (360f / Spins));

                // Recalculado a cada volta: o rodopio dura ~0,4s e o jogador continua
                // andando durante ele.
                Vector2 center = (Vector2)user.transform.position + direction * (reach * 0.5f);
                float angle = Vector2.SignedAngle(Vector2.up, direction);

                WeaponSwing.Spawn(user.transform, direction, boxSize, weapon.Tint,
                    0f, SpinInterval, WeaponSwing.Style.Sweep);

                var impact = new MeleeAttack.Impact(0f, Knockback);
                MeleeAttack.HitBox(center, boxSize, angle, damage, user, impact, weapon.Tint);

                CameraShake.Play(0.45f);

                yield return new WaitForSeconds(SpinInterval);
            }
        }

        private static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            return new Vector2(
                direction.x * cos - direction.y * sin,
                direction.x * sin + direction.y * cos);
        }
    }
}
