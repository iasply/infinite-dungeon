using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// O personagem perdeu o controle do corpo por um instante: atordoado pelo martelo ou
    /// arremessado pela espada. Enquanto durar, quem o controla não deve mexer nele.
    ///
    /// Um componente só para os dois efeitos de propósito: do ponto de vista de quem
    /// dirige o personagem, "atordoado" e "sendo empurrado" são a mesma coisa — não é a
    /// minha vez de mandar. Dois componentes exigiriam os dois serem consultados sempre.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Stagger : MonoBehaviour
    {
        /// <summary>Quanto tempo o empurrão tira o controle, independente da força.</summary>
        private const float PushDuration = 0.25f;

        /// <summary>Freio aplicado ao arremesso, para ele perder força em vez de deslizar.</summary>
        private const float PushDamping = 6f;

        private static readonly Color MarkerColor = new Color(1f, 0.9f, 0.25f);

        private Rigidbody2D body;
        private Transform marker;
        private float until;
        private bool pushing;

        /// <summary>True enquanto o personagem não responde a quem o controla.</summary>
        public bool IsStaggered => Time.time < until;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        /// <summary>Quanto do atordoamento recebido vale. Menor que 1 nos chefes; 0 os torna imunes.</summary>
        public float StunScale { get; set; } = 1f;

        public void Stun(float seconds)
        {
            seconds *= StunScale;
            if (seconds <= 0f)
            {
                return;
            }

            // Mathf.Max e não soma: dois martelos seguidos estendem até o mais longo dos
            // dois, em vez de empilhar num atordoamento eterno.
            until = Mathf.Max(until, Time.time + seconds);
            ShowMarker(true);
        }

        public void Push(Vector2 direction, float force)
        {
            if (force <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            body.linearVelocity = direction.normalized * force;
            pushing = true;

            until = Mathf.Max(until, Time.time + PushDuration);
            ShowMarker(true);
        }

        private void FixedUpdate()
        {
            if (!IsStaggered)
            {
                pushing = false;
                ShowMarker(false);
                return;
            }

            if (pushing)
            {
                // o arremesso morre sozinho; sem isto o personagem sairia deslizando
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero,
                    PushDamping * Time.fixedDeltaTime);
            }
            else
            {
                body.linearVelocity = Vector2.zero; // atordoado fica parado
            }
        }

        /// <summary>Ponto amarelo acima da cabeça: sem ele o inimigo só pareceria travado.</summary>
        private void ShowMarker(bool visible)
        {
            if (marker == null)
            {
                if (!visible)
                {
                    return;
                }

                var go = new GameObject("StaggerMarker", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                go.transform.localScale = Vector3.one * 0.22f;

                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = CombatSprites.Circle;
                renderer.color = MarkerColor;
                renderer.sortingOrder = 12;

                marker = go.transform;
            }

            marker.gameObject.SetActive(visible);
        }
    }
}
