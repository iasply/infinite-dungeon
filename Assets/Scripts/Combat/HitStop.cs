using System.Collections;
using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Congela o jogo por um piscar de olhos quando um golpe pesado conecta. É o truque
    /// mais forte da lista de impacto e também o mais fácil de exagerar: a pausa faz o
    /// golpe "pegar", mas usada em todo golpe transforma a luta num engasgo contínuo.
    ///
    /// Por isso quem chama (<see cref="Impact"/>) só aciona acima de um limiar de dano, e a
    /// pausa é curta e medida em tempo REAL — usar tempo de jogo aqui seria esperar por um
    /// relógio que acabou de ser parado, e o jogo nunca voltaria.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        private const float MaxDuration = 0.055f;
        private const float FrozenScale = 0.08f;

        private static HitStop instance;

        private Coroutine running;

        public static void Play(float strength)
        {
            if (instance == null)
            {
                var go = new GameObject("HitStop") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HitStop>();
            }

            instance.Begin(strength);
        }

        private void Begin(float strength)
        {
            if (running != null)
            {
                // Dois golpes quase juntos não podem empilhar duas pausas: a segunda
                // reiniciaria o relógio e devolveria a escala errada ao terminar.
                StopCoroutine(running);
            }

            running = StartCoroutine(Freeze(MaxDuration * Mathf.Clamp01(strength)));
        }

        private IEnumerator Freeze(float duration)
        {
            Time.timeScale = FrozenScale;

            yield return new WaitForSecondsRealtime(duration);

            // se o jogo foi pausado durante a pausa de impacto, quem manda é o menu de pausa
            Time.timeScale = ProceduralHappy.Game.PauseMenu.IsPaused ? 0f : 1f;
            running = null;
        }

        private void OnDisable()
        {
            // Se este objeto morrer no meio da pausa, o jogo ficaria em câmera lenta para
            // sempre — e sem nada na tela explicando por quê.
            Time.timeScale = 1f;
        }
    }
}
