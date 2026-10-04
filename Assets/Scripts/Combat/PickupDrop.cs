using UnityEngine;
using ProceduralHappy.Gear;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Base de tudo que fica largado no chão esperando um E: o colisor de alcance, o
    /// aviso de chegada/saída e a flutuação. O que cada item É fica nas subclasses, que
    /// só respondem "como me descrevo" e "como me troco".
    ///
    /// O trigger é o que avisa — ninguém varre o chão atrás de item.
    /// </summary>
    public abstract class PickupDrop : MonoBehaviour, IInteractable
    {
        /// <summary>Alcance da troca: é o raio deste trigger que define de onde o E funciona.</summary>
        protected const float PickupRadius = 0.4f;

        private const float BobAmplitude = 0.08f;
        private const float BobSpeed = 2.2f;

        private Vector3 restPosition;
        private float bobPhase;

        public abstract InteractionOffer Describe(IEquipmentHolder holder);

        public abstract void Use(IEquipmentHolder holder);

        /// <summary>Tecla F. Só armas e armaduras sobrescrevem (guardar no inventário).</summary>
        public virtual void UseAlternate(IEquipmentHolder holder) { }

        /// <summary>Monta a parte comum. Chamado pelas fábricas das subclasses.</summary>
        protected void InitializeDrop()
        {
            var collider = gameObject.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = PickupRadius;

            restPosition = transform.localPosition;
            // fases diferentes pra dois itens lado a lado não flutuarem em sincronia
            bobPhase = Random.value * Mathf.PI * 2f;
        }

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
            // Destruído (ou desligado) com o jogador em cima: o OnTriggerExit2D não vem
            // nesse caso. Sem este aviso, quem escuta ficaria segurando um item que não
            // existe mais e mostrando a ficha dele para sempre.
            InteractionChannel.RaiseExited(this);
        }

        protected virtual void Update()
        {
            bobPhase += Time.deltaTime * BobSpeed;
            transform.localPosition = restPosition + new Vector3(0f, Mathf.Sin(bobPhase) * BobAmplitude, 0f);
        }
    }
}
