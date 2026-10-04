using UnityEngine;
using ProceduralHappy.Combat;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// A arrancada: de vez em quando o inimigo se prepara por um instante e cruza o espaço
    /// até o jogador num impulso, em vez de vir andando a vida toda.
    ///
    /// O problema que ela resolve é o inimigo corpo a corpo ser fácil de manter longe. Ele
    /// anda mais devagar que o jogador, então bastava recuar sempre para nunca ser tocado —
    /// a luta virava um passeio de costas. Com a arrancada, a distância deixa de ser um
    /// abrigo permanente: ela se fecha sozinha às vezes, e o jogador tem que resolver o
    /// inimigo em vez de só se afastar dele.
    ///
    /// Quem carrega martelo dá DOIS impulsos emendados, reapontando no meio — ele é o mais
    /// lento de todos e o que mais precisa estar colado. Quem decide isso é o
    /// <see cref="EnemyArsenal.LungeBursts"/>, não este componente.
    ///
    /// Para não virar o oposto (ser alcançado do nada), ela é anunciada: o inimigo PARA e
    /// um risco cresce no chão mostrando por onde ele vai passar, por 0,18s antes de sair.
    /// Esse instante é o que dá para ler e reagir — mesma ideia do balanço antes do golpe de
    /// martelo. O impulso não machuca; ele só encosta. O que dói é o golpe comum que vem
    /// depois, e esse já tem as regras dele.
    ///
    /// A velocidade é controlada por AQUI enquanto ela dura — mesmo arranjo do
    /// <see cref="Stagger"/>: quem dirige o inimigo consulta <see cref="IsBusy"/> e tira a
    /// mão do corpo, em vez de dois lugares disputarem o Rigidbody no mesmo quadro.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyLunge : MonoBehaviour
    {
        /// <summary>Aviso: parado e com o risco à mostra. É o tempo de reação do jogador.</summary>
        private const float WindupSeconds = 0.18f;

        /// <summary>
        /// Aviso do SEGUNDO impulso em diante. Mais curto que o primeiro de propósito: o
        /// jogador já sabe que uma arrancada está acontecendo, então o aviso aqui só
        /// precisa dizer para ONDE — e um aviso cheio no meio quebraria o movimento em duas
        /// investidas soltas em vez de uma sequência.
        /// </summary>
        private const float FollowUpWindupSeconds = 0.09f;

        private const float DashSeconds = 0.2f;
        private const float DashSpeed = 14f;

        /// <summary>
        /// Espera entre uma arrancada e a próxima, sorteada dentro desta faixa. A faixa é
        /// larga de propósito: um intervalo fixo viraria ritmo decorado, e numa sala com
        /// vários inimigos todos arrancariam juntos.
        /// </summary>

        /// <summary>
        /// Distância (em blocos) em que a arrancada faz sentido. Perto demais ela não
        /// encurta nada e só atravessa o jogador; longe demais ela acaba no meio do
        /// caminho, gastando o aviso à toa.
        /// </summary>
        private const float MinTiles = 1.5f;

        private const float TrailInterval = 0.03f;

        /// <summary>Espera sorteada entre arrancadas, nos valores do menu de cheats.</summary>
        private float NextInterval()
        {
            float min = Game.Cheats.LungeMinInterval.Value;
            return Random.Range(min, Mathf.Max(min, Game.Cheats.LungeMaxInterval.Value)) * IntervalScale;
        }

        /// <summary>Comprimento do risco de aviso, em blocos — mais ou menos onde ela acaba.</summary>
        private const float TellLength = 1.8f;

        private static readonly Color TellColor = new Color(1f, 0.55f, 0.2f, 0.75f);

        private Rigidbody2D body;
        private SpriteRenderer sprite;
        private Stagger stagger;
        private Transform tell;

        private Vector2 direction;
        private float windupRemaining;
        private float currentWindup;
        private float dashRemaining;
        private float readyAt;
        private float trailTimer;
        private int burstsLeft;

        /// <summary>
        /// Quantos impulsos seguidos cada arrancada dá. Quem monta o inimigo define — vem
        /// do <see cref="EnemyArsenal.LungeBursts"/>, porque é a arma dele que diz se um
        /// impulso resolve.
        /// </summary>
        public int Bursts { get; set; } = 1;

        /// <summary>
        /// Quem ele está tentando alcançar. Usado só para reapontar ENTRE um impulso e o
        /// seguinte: sem isto, o segundo sairia na mesma direção do primeiro e uma esquiva
        /// só escaparia dos dois — a sequência não valeria mais que um impulso longo.
        /// </summary>
        public Transform Target { get; set; }

        /// <summary>
        /// Onde o alvo estará daqui a N segundos. Opcional: com ele, o impulso mira à
        /// frente de quem se move em vez de onde a pessoa ESTAVA — e é isso que faz correr
        /// em linha reta ou dar dash deixar de ser uma esquiva garantida.
        /// </summary>
        public System.Func<float, Vector2> Predict { get; set; }

        /// <summary>Multiplica a espera entre arrancadas (menor = mais frequente). Os chefes usam menos que 1.</summary>
        public float IntervalScale { get; set; } = 1f;

        /// <summary>Tempo que o impulso leva para chegar, para quem mira calcular a antecipação.</summary>
        public static float LeadTime(float distance) => WindupSeconds + Mathf.Min(DashSeconds, distance / DashSpeed);

        /// <summary>
        /// O jogador acabou de gastar um dash: a próxima arrancada fica disponível já, sem
        /// esperar o intervalo. Ele está sem fôlego e sem o impulso — é a hora de apertar.
        /// </summary>
        public void Punish()
        {
            readyAt = Mathf.Min(readyAt, Time.time + 0.1f);
        }

        /// <summary>True enquanto a arrancada manda no corpo: quem dirige o inimigo espera.</summary>
        public bool IsBusy => windupRemaining > 0f || dashRemaining > 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            sprite = GetComponent<SpriteRenderer>();
            stagger = GetComponent<Stagger>();

            // Já nasce esperando: sem isto, todo inimigo da sala arrancaria no primeiro
            // quadro em que enxergasse o jogador.
            readyAt = Time.time + NextInterval();
        }

        /// <summary>
        /// Pede uma arrancada nesta direção. Devolve false — e não faz nada — se ainda não
        /// é hora ou se a distância não é a dela. Quem chama não precisa saber de nada
        /// disso: pode pedir todo quadro, que o "às vezes" é decidido aqui dentro.
        /// </summary>
        public bool TryStart(Vector2 toPlayer, float distance, float tileSize)
        {
            if (IsBusy || Time.time < readyAt || toPlayer.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            float tiles = tileSize > 0.0001f ? distance / tileSize : distance;
            if (tiles < MinTiles || tiles > Game.Cheats.LungeRange.Value)
            {
                return false;
            }

            burstsLeft = Mathf.Max(1, Bursts);
            BeginBurst(toPlayer.normalized, WindupSeconds);
            return true;
        }

        /// <summary>
        /// Arma um impulso: o aviso, e o impulso que vem logo atrás dele.
        ///
        /// A direção é travada AQUI, no aviso, e não relida na hora de sair — é o que torna
        /// o aviso uma informação de verdade. Se ela seguisse o jogador durante a
        /// preparação, a arrancada seria teleguiada e não haveria como desviar.
        /// </summary>
        private void BeginBurst(Vector2 aim, float windup)
        {
            direction = aim;
            currentWindup = windup;
            windupRemaining = windup;
            dashRemaining = DashSeconds;
            trailTimer = 0f;
        }

        private void Update()
        {
            if (!IsBusy)
            {
                return;
            }

            // Martelado ou arremessado no meio: o corpo passa a ser do Stagger, e a
            // arrancada morre aqui. Interromper uma investida é a recompensa de acertar o
            // inimigo durante o aviso.
            if (stagger != null && stagger.IsStaggered)
            {
                Stop();
                return;
            }

            if (windupRemaining > 0f)
            {
                windupRemaining -= Time.deltaTime;
                ShowTell(1f - Mathf.Clamp01(windupRemaining / currentWindup));

                if (windupRemaining <= 0f)
                {
                    HideTell();
                }

                return;
            }

            dashRemaining -= Time.deltaTime;

            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = TrailInterval;

                // Sem o rastro, 0,2s de deslocamento rápido leem como o inimigo ter
                // piscado de um ponto ao outro. É o mesmo recurso do dash do jogador.
                Afterimage.Spawn(sprite, 0.25f, 0.5f);
            }

            if (dashRemaining > 0f)
            {
                return;
            }

            // Fim de um impulso. Se ainda sobrou (o martelo tem dois), ele reaponta e
            // emenda o seguinte em vez de encerrar — é a esquiva do jogador que o segundo
            // impulso está atrás de corrigir.
            burstsLeft--;
            if (burstsLeft > 0)
            {
                BeginBurst(AimAtTarget(), FollowUpWindupSeconds);
                return;
            }

            Stop();
        }

        /// <summary>Para onde o próximo impulso vai. Sem alvo vivo, segue a direção atual.</summary>
        private Vector2 AimAtTarget()
        {
            if (Target == null)
            {
                return direction;
            }

            Vector2 aimPoint = Predict != null ? Predict(FollowUpWindupSeconds + DashSeconds * 0.5f) : (Vector2)Target.position;
            Vector2 toTarget = aimPoint - (Vector2)transform.position;
            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : direction;
        }

        private void FixedUpdate()
        {
            if (!IsBusy)
            {
                return;
            }

            // Parado durante o aviso, e a toda durante o impulso. Escrito todo quadro
            // físico em vez de um empurrão único: um AddForce morreria no primeiro corpo
            // que encostasse, e a arrancada pararia no lugar.
            body.linearVelocity = windupRemaining > 0f ? Vector2.zero : direction * DashSpeed;
        }

        private void Stop()
        {
            windupRemaining = 0f;
            dashRemaining = 0f;
            burstsLeft = 0;
            body.linearVelocity = Vector2.zero;
            readyAt = Time.time + NextInterval();

            HideTell();
        }

        /// <summary>
        /// O risco que cresce no chão, do inimigo para onde ele vai. É um objeto à parte, e
        /// não uma cor no sprite dele, porque a cor do inimigo já tem dois donos — a arma
        /// que ele carrega e a piscada do <see cref="HitFlash"/>. Um terceiro escrevendo
        /// nela deixaria o inimigo com a cor errada na primeira vez que os dois se
        /// cruzassem.
        /// </summary>
        /// <param name="growth">0 no início do aviso, 1 quando ele acaba.</param>
        private void ShowTell(float growth)
        {
            if (tell == null)
            {
                var go = new GameObject("LungeTell", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);

                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = CombatSprites.Square;
                renderer.color = TellColor;
                renderer.sortingOrder = 0; // atrás do inimigo: é chão, não corpo

                tell = go.transform;
            }

            float length = TellLength * growth;

            tell.gameObject.SetActive(true);
            tell.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            tell.localScale = new Vector3(0.18f, length, 1f);
            tell.localPosition = (Vector3)(direction * (length * 0.5f));
        }

        private void HideTell()
        {
            if (tell != null)
            {
                tell.gameObject.SetActive(false);
            }
        }
    }
}
