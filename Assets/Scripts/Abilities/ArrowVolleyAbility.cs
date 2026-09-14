using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ARCO — Saraivada. Um leque largo de flechas de uma vez, cobrindo quase tudo que
    /// está à frente.
    ///
    /// O arco é a arma que acerta um alvo de longe e sofre quando vários vêm juntos: é
    /// uma flecha a cada 1,2s contra três inimigos avançando. A saraivada responde
    /// exatamente a isso — troca a precisão de um tiro por cobertura, e o que ela resolve
    /// é ser cercado à distância.
    /// </summary>
    public class ArrowVolleyAbility : ISpecialAbility
    {
        private const int ArrowCount = 11;
        private const float SpreadDegrees = 150f;
        private const float DamageMultiplier = 0.55f;
        private const float SpeedMultiplier = 1.15f;

        public string DisplayName => "Saraivada";

        public void Execute(in AbilityContext context)
        {
            WeaponDefinition weapon = context.Weapon;

            // Cada flecha dói menos que uma comum, mas são 11: quem está na frente de tudo
            // leva várias e quem está na borda do leque leva uma. É a distribuição que
            // separa a saraivada de "um tiro muito forte".
            float damage = weapon.Damage * DamageMultiplier;
            float speed = weapon.ProjectileSpeed * SpeedMultiplier;

            float baseAngle = Mathf.Atan2(context.Aim.y, context.Aim.x) * Mathf.Rad2Deg;
            float step = SpreadDegrees / (ArrowCount - 1);

            for (int i = 0; i < ArrowCount; i++)
            {
                float angle = (baseAngle - SpreadDegrees * 0.5f + step * i) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                Vector3 spawn = (Vector3)context.Position + (Vector3)(direction * (context.TileSize * 0.6f));

                Projectile.Spawn(spawn, direction, speed, weapon.ProjectileLifetime,
                    damage, context.User, weapon.Tint);
            }

            // O estouro no ponto de partida dá o "estalo" do disparo; sem ele, onze
            // flechas simplesmente aparecem no ar.
            Impact.Play(context.Position, null, weapon.Tint, weapon.Damage);
        }
    }
}
