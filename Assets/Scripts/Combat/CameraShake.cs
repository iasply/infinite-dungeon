using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Treme a câmera por um instante. É o que faz o golpe ser sentido fora do ponto onde
    /// ele encostou — sem isso, um martelo pesado e uma flecha fraca acontecem com a mesma
    /// intensidade na tela.
    ///
    /// O componente se instala sozinho na câmera principal na primeira vez que alguém pede,
    /// então nenhuma cena precisa ser montada para isto funcionar.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        private const float Duration = 0.12f;
        private const float MaxOffset = 0.22f;

        private static CameraShake instance;

        private Vector3 restPosition;
        private float remaining;
        private float amplitude;

        public static void Play(float strength)
        {
            if (instance == null)
            {
                Camera cam = Camera.main;
                if (cam == null)
                {
                    return;
                }

                instance = cam.GetComponent<CameraShake>();
                if (instance == null)
                {
                    instance = cam.gameObject.AddComponent<CameraShake>();
                }
            }

            instance.Begin(strength);
        }

        private void Begin(float strength)
        {
            // A posição de descanso é lida ao COMEÇAR uma trepidação nova, nunca no meio de
            // uma: o LevelRuntime reposiciona a câmera ao montar a sala, e uma posição
            // guardada de antes disso devolveria a câmera para o lugar errado no fim.
            if (remaining <= 0f)
            {
                restPosition = transform.position;
            }

            remaining = Duration;
            amplitude = Mathf.Max(amplitude, MaxOffset * Mathf.Clamp01(strength));
        }

        private void LateUpdate()
        {
            if (remaining <= 0f)
            {
                return;
            }

            remaining -= Time.unscaledDeltaTime;

            if (remaining <= 0f)
            {
                transform.position = restPosition;
                amplitude = 0f;
                return;
            }

            // Decai junto com o tempo restante: uma trepidação de amplitude constante que
            // corta de repente parece um defeito, não uma pancada.
            float decay = remaining / Duration;
            Vector2 offset = Random.insideUnitCircle * (amplitude * decay);

            transform.position = restPosition + new Vector3(offset.x, offset.y, 0f);
        }
    }
}
