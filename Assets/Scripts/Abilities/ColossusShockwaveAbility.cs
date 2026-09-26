using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// MARTELO (só o chefe) — Rachadura. Ergue o martelo e crava no chão ONDE ELE ESTÁ:
    /// uma rachadura corre na direção do jogador e estoura em três pontos, cada vez mais
    /// longe.
    ///
    /// O Colosso já tem a Investida, que resolve "chegar perto" correndo até lá. Esta é o
    /// oposto: alcança de longe sem sair do lugar — pune quem decidiu manter distância dele
    /// achando que só quem chega perto apanha.
    /// </summary>
    public class ColossusShockwaveAbility : ISpecialAbility
    {
        private const int Steps = 3;
        private const float StepTiles = 2.2f;
        private const float StepInterval = 0.14f;
        private const float Windup = 0.28f;
        private const float DamageMultiplier = 0.85f;
        private const float StunSeconds = 0.5f;
        private const float WidthTiles = 1.6f;

        public string DisplayName => "Rachadura";

        public void Execute(in AbilityContext context)
        {
            context.Runner.StartCoroutine(Crack(context.User, context.Aim, context.TileSize, context.Weapon));
        }

        private static IEnumerator Crack(GameObject user, Vector2 aim, float tileSize, WeaponDefinition weapon)
        {
            var boxSize = new Vector2(WidthTiles * tileSize, StepTiles * tileSize);

            // Ergue no lugar: o mesmo gesto do martelo comum, só que sem correr até lá antes.
            WeaponSwing.Spawn(user.transform, aim, boxSize, weapon.Tint, Windup, 0.15f, WeaponSwing.Style.Slam);
            yield return new WaitForSeconds(Windup);

            if (user == null)
            {
                yield break;
            }

            Vector2 origin = user.transform.position;
            float damage = weapon.Damage * DamageMultiplier;
            float angle = Vector2.SignedAngle(Vector2.up, aim);
            var impact = new MeleeAttack.Impact(StunSeconds, 0f);

            for (int i = 0; i < Steps; i++)
            {
                Vector2 center = origin + aim * (StepTiles * tileSize * (i + 1));
                bool lastStep = i == Steps - 1;

                // Toca o estalo sempre, acerte ou não: sem isto, uma rachadura que passa
                // por chão vazio não deixaria nenhum rastro na tela.
                Impact.Play(center, null, weapon.Tint, 0f);
                MeleeAttack.HitBox(center, boxSize, angle, damage, user, impact, weapon.Tint);

                // O último estouro é o que fecha a rachadura — maior, com um instante de
                // congelamento, pra ler como o golpe final e não mais um passo igual aos
                // outros dois.
                if (lastStep)
                {
                    ImpactBurst.Spawn(center, weapon.Tint, 1f, big: true);
                    HitStop.Play(0.7f);
                    CameraShake.Play(0.8f);
                }
                else
                {
                    CameraShake.Play(0.5f);
                }

                yield return new WaitForSeconds(StepInterval);
            }
        }
    }
}
