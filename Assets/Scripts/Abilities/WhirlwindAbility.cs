using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ESPADA (só o chefe Duelista) — Rodopio. Gira em volta de si mesmo por alguns golpes,
    /// acertando os 360° e empurrando tudo para longe.
    ///
    /// Era a especial comum da espada; virou a exclusiva do Duelista quando o corte comum
    /// passou a ser em meia lua (180°, ver <see cref="Combat.MeleeAttack.HitArc"/>) em vez
    /// de uma caixa estreita de 1 bloco de largura — cobrir "os lados" deixou de ser a
    /// lacuna óbvia que só esta habilidade resolvia. Como golpe de CHEFE, continua valendo:
    /// um Duelista cercado que gira e empurra todo mundo pra longe é um momento à parte, não
    /// mais um remendo pra fraqueza da arma.
    /// </summary>
    public class WhirlwindAbility : ISpecialAbility
    {
        private const float TelegraphSeconds = 0.1f;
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
            // Um giro rápido do próprio corpo antes de sair batendo — o aviso de que o
            // chefe vai girar, não só o martelo/espada comum encostando.
            yield return AbilityMotion.ChargeGlow(user, weapon.Tint, TelegraphSeconds);

            if (user == null)
            {
                yield break;
            }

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

                bool lastSpin = i == Spins - 1;

                // A última volta fecha o golpe: estouro garantido (mesmo sem acertar
                // ninguém), câmera mais forte e um instante de congelamento — o resto do
                // combate já usa isso pros golpes fatais, a especial do chefe merece o
                // mesmo peso no arremate.
                if (lastSpin)
                {
                    ImpactBurst.Spawn(center, weapon.Tint, 1f, big: true);
                    HitStop.Play(0.7f);
                    CameraShake.Play(0.8f);
                }
                else
                {
                    CameraShake.Play(0.45f);
                }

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
