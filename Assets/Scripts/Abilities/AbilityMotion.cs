using System.Collections;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Enemy;
using ProceduralHappy.Player;
using ProceduralHappy.Room;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// O que toda habilidade que empurra o próprio corpo pelo mundo precisa (a investida do
    /// martelo, o dash da espada): travar o controlador de movimento, atravessar inimigos
    /// no caminho, e um aviso visual antes de sair.
    /// </summary>
    public static class AbilityMotion
    {
        /// <summary>
        /// Trava o corpo de quem usa a habilidade contra o próprio controlador de movimento
        /// (<see cref="PlayerController"/> ou <see cref="EnemyCombat"/>) enquanto ela empurra
        /// o Rigidbody por conta própria.
        ///
        /// Sem isto, o FixedUpdate do controlador reescreve a velocidade pro que as teclas
        /// (ou a perseguição) dizem no PRÓXIMO passo físico. Como a habilidade só atualiza a
        /// velocidade uma vez por quadro RENDERIZADO (dentro de uma corrotina), ela perde
        /// essa disputa contra o FixedUpdate quase sempre — o corpo mal sai do lugar.
        /// </summary>
        public static void Lock(GameObject user)
        {
            if (user.TryGetComponent(out PlayerController player))
            {
                player.AbilityControl = true;
            }

            if (user.TryGetComponent(out EnemyCombat enemy))
            {
                enemy.AbilityControl = true;
            }
        }

        /// <summary>
        /// Devolve o comando do corpo. Aceita <paramref name="user"/> já destruído (a
        /// habilidade pode terminar depois de o dono ter morrido no meio dela) — nesse caso
        /// não faz nada, o próprio objeto já não existe mais pra travar coisa nenhuma.
        /// </summary>
        public static void Unlock(GameObject user)
        {
            if (user == null)
            {
                return;
            }

            if (user.TryGetComponent(out PlayerController player))
            {
                player.AbilityControl = false;
            }

            if (user.TryGetComponent(out EnemyCombat enemy))
            {
                enemy.AbilityControl = false;
            }
        }

        /// <summary>
        /// Liga/desliga a colisão física entre quem usa a habilidade e TODO inimigo vivo no
        /// momento — via <see cref="EnemyMarker"/>, o mesmo jeito que qualquer coisa no jogo
        /// já reconhece um inimigo. Não mexe em parede nem em buraco: só a dupla
        /// atacante-inimigo é afetada, então a investida/dash segue bloqueado pela sala
        /// normalmente, só não trava mais no primeiro corpo que encontrar pela frente.
        /// </summary>
        public static void SetIgnoreEnemyCollisions(GameObject user, bool ignore)
        {
            if (user == null || !user.TryGetComponent(out Collider2D userCollider))
            {
                return;
            }

            foreach (EnemyMarker enemy in Object.FindObjectsByType<EnemyMarker>(FindObjectsSortMode.None))
            {
                if (enemy != null && enemy.TryGetComponent(out Collider2D enemyCollider))
                {
                    Physics2D.IgnoreCollision(userCollider, enemyCollider, ignore);
                }
            }
        }

        /// <summary>
        /// Anel que cresce preso a quem vai usar a habilidade, durante o aviso — o
        /// "carregando" de uma especial grande. Sem isto, a única pista de que algo vinha
        /// era o personagem parado por um instante, fácil de não notar no meio da luta.
        /// </summary>
        public static IEnumerator ChargeGlow(GameObject user, Color tint, float duration)
        {
            var go = new GameObject("AbilityCharge", typeof(SpriteRenderer));
            go.transform.SetParent(user.transform, false);
            go.transform.localPosition = Vector3.zero;

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Ring;
            renderer.sortingOrder = 1;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (user == null)
                {
                    Object.Destroy(go);
                    yield break;
                }

                go.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.6f, t);
                renderer.color = new Color(tint.r, tint.g, tint.b, 0.75f * t);

                yield return null;
            }

            Object.Destroy(go);
        }
    }
}
