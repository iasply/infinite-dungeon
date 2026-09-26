using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// ARCO (só o chefe) — Chuva de Flechas. Marca alguns pontos ao redor de onde o
    /// jogador ESTÁ agora, espera um instante mostrando o risco, e as flechas caem
    /// nesses pontos.
    ///
    /// A Caçadora já tem a Rajada (reta, na mira, punindo mira ruim). Esta é o oposto:
    /// cobre uma área em vez de uma linha, e dá tempo de sair andando — o que ela explora
    /// é o jogador ficar parado disputando espaço com ela em vez de se mexer. Reforça a
    /// identidade dela (recuar e cercar) sem repetir a leitura da Rajada.
    /// </summary>
    public class HunterRainAbility : ISpecialAbility
    {
        private const int ArrowCount = 6;
        private const float SpreadTiles = 3.5f;
        private const float TelegraphSeconds = 0.65f;
        private const float ImpactRadiusTiles = 0.6f;
        private const float DamageMultiplier = 0.7f;

        public string DisplayName => "Chuva de Flechas";

        public void Execute(in AbilityContext context)
        {
            context.Runner.StartCoroutine(Rain(context.User, context.TileSize, context.Weapon));
        }

        private static IEnumerator Rain(GameObject user, float tileSize, WeaponDefinition weapon)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                yield break;
            }

            // Os pontos são sorteados AGORA, em volta de onde o jogador está NESTE
            // instante — não perseguem ele durante o aviso, senão nunca haveria como sair
            // debaixo, e a chuva viraria uma flecha comum com passos extras.
            Vector2 center = player.transform.position;
            float impactSize = ImpactRadiusTiles * tileSize * 2f;

            var points = new Vector2[ArrowCount];
            var tells = new Transform[ArrowCount];

            for (int i = 0; i < ArrowCount; i++)
            {
                points[i] = center + Random.insideUnitCircle * (SpreadTiles * tileSize);
                tells[i] = CreateTell(points[i], weapon.Tint);
            }

            float elapsed = 0f;
            while (elapsed < TelegraphSeconds)
            {
                // O dono pode ter morrido no meio do aviso — a chuva já foi anunciada, mas
                // os riscos no chão são objetos à parte e não somem sozinhos com ele.
                if (user == null)
                {
                    DestroyTells(tells);
                    yield break;
                }

                elapsed += Time.deltaTime;
                float grow = Mathf.Clamp01(elapsed / TelegraphSeconds);

                for (int i = 0; i < tells.Length; i++)
                {
                    if (tells[i] != null)
                    {
                        tells[i].localScale = Vector3.one * (impactSize * grow);
                    }
                }

                yield return null;
            }

            DestroyTells(tells);

            float damage = weapon.Damage * DamageMultiplier;
            var size = Vector2.one * impactSize;
            var noImpact = new MeleeAttack.Impact(0f, 0f);

            foreach (Vector2 point in points)
            {
                Impact.Play(point, null, weapon.Tint, 0f); // estalo visível mesmo se ninguém estiver lá
                MeleeAttack.HitBox(point, size, 0f, damage, user, noImpact, weapon.Tint);
                ImpactBurst.Spawn(point, weapon.Tint, 1f, big: true);
            }

            // A chuva inteira pousa no mesmo instante — um congelamento curto marca esse
            // instante como um só golpe grande, não seis flechas soltas caindo juntas.
            HitStop.Play(0.7f);
            CameraShake.Play(0.75f);
        }

        private static Transform CreateTell(Vector2 point, Color tint)
        {
            var go = new GameObject("RainTell", typeof(SpriteRenderer));
            go.transform.position = point;
            go.transform.localScale = Vector3.zero;

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Ring;
            renderer.color = new Color(tint.r, tint.g, tint.b, 0.85f);
            renderer.sortingOrder = 0;

            return go.transform;
        }

        private static void DestroyTells(Transform[] tells)
        {
            foreach (Transform tell in tells)
            {
                if (tell != null)
                {
                    Object.Destroy(tell.gameObject);
                }
            }
        }
    }
}
