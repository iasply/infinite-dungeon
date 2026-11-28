using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ARCO — Rajada. Uma enxurrada de flechas em linha reta, todas na direção apontada,
    /// disparadas uma atrás da outra.
    ///
    /// O arco é a arma que acerta um alvo de longe e sofre quando vários vêm juntos: é uma
    /// flecha a cada 1,2s contra três inimigos avançando. A rajada responde a isso abrindo
    /// um corredor — como a flecha some no primeiro corpo que encontra, a fila de tiros vai
    /// derrubando quem estiver enfileirado naquela direção, e quem estiver sozinho na mira
    /// leva a rajada inteira.
    ///
    /// Antes era um leque de 150°, e era o golpe errado para a arma: cobria tudo em volta,
    /// que é justamente o que o arco NÃO deveria resolver, e cada flecha ia para um lado
    /// diferente do que o jogador estava mirando. A linha reta devolve a mira ao jogador —
    /// ela erra inteira se ele apontar mal.
    /// </summary>
    public class ArrowVolleyAbility : ISpecialAbility
    {
        private const float TelegraphSeconds = 0.1f;
        private const int ArrowCount = 9;

        /// <summary>
        /// Espaço entre um disparo e o seguinte. Curto o bastante para soar como uma coisa
        /// só, longo o bastante para as flechas saírem separadas no ar em vez de virarem um
        /// borrão — é esse intervalo que faz a rajada parecer uma onda andando.
        /// </summary>
        private const float ShotInterval = 0.055f;

        private const float DamageMultiplier = 0.4f;
        private const float SpeedMultiplier = 1.25f;

        public string DisplayName => "Rajada";

        public void Execute(in AbilityContext context)
        {
            // A direção é travada AQUI, no disparo, e não lida a cada flecha: a rajada é
            // uma linha reta, e deixá-la seguir o mouse durante o meio segundo de tiro a
            // transformaria num varredor — o leque que acabou de sair daqui.
            context.Runner.StartCoroutine(Fire(context.User, context.Aim, context.TileSize,
                context.Weapon));
        }

        private static IEnumerator Fire(GameObject user, Vector2 direction, float tileSize,
            WeaponDefinition weapon)
        {
            // Puxada do arco antes da rajada — sem isto, nove flechas saíam de um
            // personagem parado sem nenhum aviso de que algo maior estava vindo.
            yield return AbilityMotion.ChargeGlow(user, weapon.Tint, TelegraphSeconds);

            if (user == null)
            {
                yield break;
            }

            // Cada flecha dói menos que uma comum, mas são nove e todas na mesma linha:
            // contra um alvo parado a soma é bem maior que um tiro normal, e contra nada é
            // a barra de adrenalina inteira jogada fora. É esse o trato.
            float damage = weapon.Damage * DamageMultiplier;
            float speed = weapon.ProjectileSpeed * SpeedMultiplier;
            float offset = tileSize * 0.6f;

            // Estouro de saída maior que o de cada flecha — marca a rajada começando, não
            // só mais um tiro comum.
            ImpactBurst.Spawn(user.transform.position + (Vector3)(direction * offset),
                weapon.Tint, 1f, big: true);

            for (int i = 0; i < ArrowCount; i++)
            {
                // O dono pode ter morrido no meio da rajada — e aí ela morre junto, como a
                // investida do martelo. A corrotina roda nele, mas o objeto ainda responde
                // por um quadro depois do Destroy.
                if (user == null)
                {
                    yield break;
                }

                Vector3 spawn = user.transform.position + (Vector3)(direction * offset);

                Projectile.Spawn(spawn, direction, speed, weapon.ProjectileLifetime,
                    damage, user, weapon.Tint);

                bool lastArrow = i == ArrowCount - 1;

                // Um estouro pequeno por disparo, na medida do dano de UMA flecha: é o
                // coice do arco. Com a força da rajada inteira a câmera tremeria nove
                // vezes seguidas e o tiro viraria um terremoto — exceto a última, que fecha
                // a rajada com um pouco mais de peso.
                if (VisualOnly.Is(user))
                {
                    ImpactBurst.Spawn(spawn, weapon.Tint, 0.3f); // só o coice visual: sem tremer a câmera de quem apanha
                }
                else
                {
                    Impact.Play(spawn, null, weapon.Tint, damage);
                }

                if (lastArrow && !VisualOnly.Is(user))
                {
                    CameraShake.Play(0.6f);
                }

                yield return new WaitForSeconds(ShotInterval);
            }
        }
    }
}
