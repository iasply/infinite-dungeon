using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ESPADA — Corte Relâmpago. Uma preparação visível, um dash GIGANTE na mira — o dobro
    /// do alcance do dash comum do jogador —, cortando tudo numa faixa larga ao longo do
    /// caminho inteiro percorrido, do início ao fim.
    ///
    /// Substitui o antigo Rodopio como a especial COMUM da espada (jogador, inimigo comum
    /// e a metade "compartilhada" do chefe Duelista — o Rodopio virou a exclusiva dele, ver
    /// <see cref="BossMoveset"/>). A espada sempre foi a arma de alcance curto e cadência
    /// rápida do jogo, e a fraqueza dela sempre foi precisar estar perto. O Rodopio
    /// resolvia "fui cercado"; o Corte Relâmpago resolve o problema mais comum, "o alvo
    /// está longe" — atravessa a sala cortando tudo no caminho, em vez de só chegar lá.
    ///
    /// É a ultimate da arma mais comum do jogo, então precisa PARECER uma: um anel
    /// carregando antes de sair, estouros ao longo do caminho inteiro (não só na chegada) e
    /// um instante de congelamento no corte final — sem isso ela lia como "só um dash".
    /// </summary>
    public class SwordDashAbility : ISpecialAbility
    {
        private const float TelegraphSeconds = 0.16f;

        /// <summary>O dash comum do jogador anda 19 * 0,15 = 2,85 blocos. O dobro disso.</summary>
        private const float DashDistanceTiles = 5.7f;

        private const float DashSpeed = 19f;
        private const float DashDuration = DashDistanceTiles / DashSpeed;

        /// <summary>Largura da faixa cortada — bem mais larga que o corte comum, de propósito: é a ultimate.</summary>
        private const float BandWidthTiles = 4f;

        private const float DamageMultiplier = 1.5f;
        private const float Knockback = 9f;

        /// <summary>Quantos estouros acendem ao longo do caminho, contando início e fim.</summary>
        private const int BurstPoints = 4;

        public string DisplayName => "Corte Relâmpago";

        public void Execute(in AbilityContext context)
        {
            context.Runner.StartCoroutine(Dash(context.User, context.Aim, context.TileSize, context.Weapon));
        }

        private static IEnumerator Dash(GameObject user, Vector2 aim, float tileSize, WeaponDefinition weapon)
        {
            var body = user.GetComponent<Rigidbody2D>();
            var sprite = user.GetComponent<SpriteRenderer>();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            // Anel carregando durante a preparação — sem isto, o único aviso era o
            // personagem parado por um instante, e a ultimate mais comum do jogo passava
            // batido igual a um dash qualquer.
            yield return AbilityMotion.ChargeGlow(user, weapon.Tint, TelegraphSeconds);

            if (user == null)
            {
                yield break;
            }

            Vector2 startPosition = user.transform.position;

            // Estalo de saída: marca ONDE o corte começa antes de a lâmina sequer se mover.
            ImpactBurst.Spawn(startPosition, weapon.Tint, 1f, big: true);

            // Sem isto, o FixedUpdate do PlayerController/EnemyCombat reescreve a
            // velocidade pro que as teclas (ou a perseguição) dizem no passo físico
            // seguinte, e o dash não sai do lugar — ver AbilityMotion.
            AbilityMotion.Lock(user);

            // O colisor do inimigo é sólido (bate em parede e no player ao perseguir) — sem
            // desligar isso, o "atravessa a sala cortando tudo" trombava no primeiro
            // inimigo no caminho e parava ali, virando um dash de meio metro. A parede
            // continua bloqueando: só a colisão CONTRA INIMIGOS é que some, e só enquanto
            // o dash dura.
            AbilityMotion.SetIgnoreEnemyCollisions(user, true);

            float elapsed = 0f;
            float trail = 0f;

            while (elapsed < DashDuration)
            {
                elapsed += Time.deltaTime;

                if (body != null)
                {
                    // Escrito todo frame, e não um impulso único: um AddForce morreria no
                    // primeiro corpo que encostasse, e o dash pararia no lugar.
                    body.linearVelocity = aim * DashSpeed;
                }

                trail -= Time.deltaTime;
                if (trail <= 0f)
                {
                    trail = 0.02f;
                    // Rastro mais presente que o dash comum: esta é a ultimate, tem que se
                    // notar mais que um passo largo.
                    Afterimage.Spawn(sprite, 0.22f, 0.7f);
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
                body.linearVelocity = Vector2.zero; // trava pro corte sair de pé firme
            }

            Vector2 endPosition = user.transform.position;
            Vector2 path = endPosition - startPosition;

            // Se ele bateu em algo no meio do caminho, o percorrido real é menor que o
            // planejado — a faixa cobre o que ele REALMENTE cruzou, não a distância cheia.
            float traveled = Mathf.Max(path.magnitude, tileSize * 0.5f);
            Vector2 mid = (startPosition + endPosition) * 0.5f;
            float angle = Vector2.SignedAngle(Vector2.up, aim);
            var bandSize = new Vector2(BandWidthTiles * tileSize, traveled);

            var impact = new MeleeAttack.Impact(0f, Knockback);
            MeleeAttack.HitBox(mid, bandSize, angle, weapon.Damage * DamageMultiplier, user, impact, weapon.Tint);

            // Estouros espalhados pelo caminho INTEIRO, não só na chegada — é o que faz o
            // corte parecer do tamanho da faixa, e não um golpe pontual no fim de um dash.
            for (int i = 0; i < BurstPoints; i++)
            {
                float t = BurstPoints <= 1 ? 0f : i / (float)(BurstPoints - 1);
                ImpactBurst.Spawn(Vector2.Lerp(startPosition, endPosition, t), weapon.Tint, 1f, big: true);
            }

            if (!VisualOnly.Is(user))
            {
                HitStop.Play(0.85f);
                CameraShake.Play(0.95f);
            }

            // Componente à parte, não corrotina: se quem bateu morrer logo em seguida (o
            // próprio golpe mata gente, é comum), a faixa não pode ficar presa na tela por
            // causa disso — ver SlashFlash.
            SlashFlash.Spawn(mid, bandSize, angle, weapon.Tint);
        }
    }
}
