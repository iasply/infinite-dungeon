using System;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// A saída do andar. A fase não acaba sozinha: ela acaba quando o jogador chega aqui e
    /// aperta E. É isso que dá tempo de pegar o que o chefe largou — antes o andar
    /// terminava no instante da morte dele e a arma sumia junto com a cena.
    ///
    /// É um <see cref="IInteractable"/> como as armas e as armaduras, e por isso ganha de
    /// graça a MESMA ficha de HUD delas: legível, do tamanho do resto da interface e
    /// escalando junto com ela. A versão anterior desenhava o aviso com um TextMesh no
    /// mundo, que nasce sem fonte nem material e não acompanha a escala da HUD —
    /// reaproveitar a ficha resolveu as duas coisas e ainda tirou código daqui.
    ///
    /// E, e não o clique: o botão esquerdo é o ataque, então clicar pra sair também daria
    /// um golpe. E é a mesma tecla de pegar item, então "interagir" é uma tecla só.
    /// </summary>
    public class LevelExitPortal : MonoBehaviour, IInteractable
    {
        private const float Radius = 0.55f;
        private const float SpinDegreesPerSecond = 70f;
        private const float PulseSpeed = 2.6f;
        private const float PulseAmount = 0.12f;

        private static readonly Color CoreColor = new Color(0.65f, 0.95f, 1f);
        private static readonly Color RingColor = new Color(0.35f, 0.55f, 1f, 0.75f);

        private Transform ring;
        private Transform core;
        private float phase;

        /// <summary>O jogador escolheu sair.</summary>
        public event Action Activated;

        public static LevelExitPortal Spawn(Transform parent, Vector3 localPosition)
        {
            var go = new GameObject("LevelExitPortal");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            Transform ring = CreatePart(go.transform, "Ring", RingColor, Radius * 2f, 5);
            Transform core = CreatePart(go.transform, "Core", CoreColor, Radius * 1.1f, 6);

            // Trigger: marca a área de interação sem bloquear passagem nem parar flecha.
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = Radius;

            var portal = go.AddComponent<LevelExitPortal>();
            portal.ring = ring;
            portal.core = core;

            return portal;
        }

        public InteractionOffer Describe(IEquipmentHolder holder) => new InteractionOffer(
            "Saída do andar",
            CoreColor,
            "o que você estiver carregando vai para o arsenal",
            "[E]  encerrar a fase",
            CombatSprites.Ring);

        public void Use(IEquipmentHolder holder) => Activated?.Invoke();

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                InteractionChannel.RaiseEntered(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                InteractionChannel.RaiseExited(this);
            }
        }

        private void OnDisable()
        {
            // Destruído com o jogador em cima: o OnTriggerExit2D não vem nesse caso, e sem
            // este aviso a ficha ficaria na tela apontando para um portal que não existe.
            InteractionChannel.RaiseExited(this);
        }

        private void Update()
        {
            phase += Time.deltaTime * PulseSpeed;

            float pulse = 1f + Mathf.Sin(phase) * PulseAmount;
            core.localScale = Vector3.one * (Radius * 1.1f * pulse);
            ring.Rotate(0f, 0f, SpinDegreesPerSecond * Time.deltaTime);
        }

        private static Transform CreatePart(Transform parent, string name, Color color, float size, int sortingOrder)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Circle;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            return go.transform;
        }
    }
}
