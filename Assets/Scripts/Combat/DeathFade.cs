using System.Collections;
using UnityEngine;
using ProceduralHappy.Enemy;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Anima a morte de quem carrega este componente: encolhe e esmaece por um instante em
    /// vez de sumir no mesmo quadro. Sem isto, o <see cref="Health"/> destruía o corpo
    /// instantaneamente — o inimigo simplesmente deixava de existir, sem nenhum peso na
    /// morte, por mais forte que o golpe final tivesse sido.
    ///
    /// Precisa que o Health adie a destruição (<see cref="Health.DeferDestruction"/>),
    /// ligado no Awake: senão o GameObject já teria sido marcado pra sumir no fim deste
    /// quadro, e a corrotina do fade nunca chegaria a rodar os próximos.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DeathFade : MonoBehaviour
    {
        private const float Duration = 0.22f;

        private Health health;

        private void Awake()
        {
            health = GetComponent<Health>();
            health.DeferDestruction = true;
        }

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable() => health.Died -= OnDied;

        private void OnDied()
        {
            // Trava o corpo no lugar: sem isto o Rigidbody continua obedecendo ao impulso
            // do último golpe (ou de uma arrancada em andamento) enquanto ele esmaece.
            if (TryGetComponent(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (TryGetComponent(out Collider2D col))
            {
                col.enabled = false;
            }

            // Um corpo morto não deveria continuar tentando agir enquanto some da tela. A
            // WorldHealthBar entra na lista por um motivo à parte: ela reescreve a cor do
            // próprio preenchimento todo quadro, e brigaria com o alfa que este fade está
            // baixando na mesma SpriteRenderer.
            DisableIfPresent<EnemyCombat>();
            DisableIfPresent<EnemyLunge>();
            DisableIfPresent<Stagger>();
            DisableIfPresent<Adrenaline>();
            DisableIfPresent<WorldHealthBar>();

            StartCoroutine(FadeOut());
        }

        private void DisableIfPresent<T>() where T : Behaviour
        {
            if (TryGetComponent(out T behaviour))
            {
                behaviour.enabled = false;
            }
        }

        private IEnumerator FadeOut()
        {
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
            var startColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                startColors[i] = renderers[i].color;
            }

            Vector3 startScale = transform.localScale;
            float elapsed = 0f;

            while (elapsed < Duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Duration);

                transform.localScale = startScale * (1f - t * 0.35f);

                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null)
                    {
                        continue;
                    }

                    Color c = startColors[i];
                    c.a *= 1f - t;
                    renderers[i].color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
