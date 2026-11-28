using System;
using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Vida genérica. Qualquer ataque que encontre este componente num Collider2D pode
    /// causar dano nele — usado tanto pelo player quanto pelos inimigos.
    /// Toda mudança sai pelo evento <see cref="Changed"/>: quem exibe vida (HUD de tela,
    /// barra de mundo) reage a ele em vez de ficar lendo o valor todo frame.
    /// </summary>
    public class Health : MonoBehaviour, IResource
    {
        [SerializeField] private float max = 100f;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsDead { get; private set; }

        /// <summary>
        /// Se true, quem escuta <see cref="Died"/> assume a destruição do objeto — dá tempo
        /// pra uma animação de morte antes do corpo sumir. Padrão false: destruição
        /// instantânea, como sempre foi. Ligado pelo <see cref="DeathFade"/>.
        /// </summary>
        public bool DeferDestruction { get; set; }

        /// <summary>
        /// Quando definido, o dano NÃO é aplicado aqui: vai para este destino. É como um
        /// adversário online (que mora em outro computador) leva o golpe — o avatar dele
        /// repassa o dano pela rede e quem aplica, com a armadura de quem apanha, é o dono.
        /// </summary>
        public Action<float> DamageRedirect { get; set; }

        public event Action<float, float> Changed;
        public event Action Died;

        private Armor armor;

        private void Awake()
        {
            Current = max;
            armor = GetComponent<Armor>();
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            if (DamageRedirect != null)
            {
                DamageRedirect(amount);
                return;
            }

            // cheat: só o jogador é poupado, os inimigos continuam levando dano
            if (ProceduralHappy.Game.Cheats.InfiniteHealth && CompareTag("Player"))
            {
                return;
            }

            // A armadura entra aqui, e não na vida máxima: ela desconta o golpe que chega,
            // então quem bate não precisa saber que ela existe.
            if (armor != null)
            {
                amount = armor.Mitigate(amount);
            }

            SetCurrent(Current - amount);

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke();

                if (!DeferDestruction)
                {
                    Destroy(gameObject);
                }
            }
        }

        /// <summary>
        /// Redefine a vida máxima e enche. Serve para quem nasce diferente do padrão — o
        /// chefe. Precisa existir porque o Awake do Health roda no instante do
        /// AddComponent, antes de quem está criando a criatura poder dizer qualquer coisa.
        /// </summary>
        public void SetMaxAndFill(float value)
        {
            max = Mathf.Max(1f, value);
            Current = max;
            Changed?.Invoke(Current, max);
        }

        /// <summary>
        /// Volta à vida com a vida cheia. Só faz sentido para quem NÃO é destruído ao morrer
        /// (<see cref="DeferDestruction"/>): é o respawn do PvP.
        /// </summary>
        public void Revive()
        {
            IsDead = false;
            SetCurrent(max);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            SetCurrent(Current + amount);
        }

        private void SetCurrent(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, max);
            if (clamped == Current)
            {
                return;
            }

            Current = clamped;
            Changed?.Invoke(Current, max);
        }
    }
}
