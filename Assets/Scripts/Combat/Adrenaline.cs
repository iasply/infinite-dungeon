using System;
using UnityEngine;
using ProceduralHappy.Game;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A barra que libera a habilidade especial da arma. Enche por três caminhos: sozinha
    /// com o tempo, a cada golpe que conecta, e num salto a cada inimigo morto.
    ///
    /// A carga passiva é o piso, não o caminho principal — quem parte para cima chega na
    /// habilidade muito antes de quem espera. É o ponto: ela recompensa pressionar.
    ///
    /// É tudo ou nada: a habilidade custa a barra CHEIA. Gastar pela metade transformaria
    /// a habilidade num segundo ataque comum, e ela deixaria de ser um momento.
    ///
    /// Implementa <see cref="IResource"/>, então a HUD desenha essa barra com o mesmo
    /// componente da vida e da estamina, sem saber o que é adrenalina.
    /// </summary>
    public class Adrenaline : MonoBehaviour, IResource
    {
        [SerializeField] private float max = 100f;

        [Tooltip("Quanto enche por segundo parado. É o piso: sozinho leva 40s.")]
        [SerializeField] private float chargePerSecond = 2.5f;

        [Tooltip("Quanto cada ponto de dano causado adiciona.")]
        [SerializeField] private float gainPerDamage = 0.3f;

        [Tooltip("Quanto cada inimigo morto adiciona, além do dano do golpe que o matou.")]
        [SerializeField] private float gainOnKill = 25f;

        [Tooltip("Multiplica TODAS as fontes de carga. Os inimigos entram acima de 1.")]
        [SerializeField] private float chargeMultiplier = 1f;

        /// <summary>
        /// O quão rápido esta barra enche, comparada ao normal. Multiplica as três fontes
        /// juntas — "carrega mais rápido" vale para o relógio, para o dano e para o abate,
        /// senão o número significaria coisas diferentes dependendo de como se joga.
        /// </summary>
        public float ChargeMultiplier
        {
            get => chargeMultiplier;
            set => chargeMultiplier = Mathf.Max(0f, value);
        }

        public float Max => max;
        public float Current { get; private set; }

        public event Action<float, float> Changed;

        /// <summary>Disparado quando a barra enche — é o gancho da HUD para avisar que dá pra usar.</summary>
        public event Action Filled;

        public bool IsFull => Current >= max;

        /// <summary>
        /// Credita um golpe que conectou a quem o deu. Estático porque quem sabe do acerto
        /// é o ataque (MeleeAttack, Projectile), que conhece o atacante mas não deve
        /// conhecer os componentes dele.
        ///
        /// O ganho é proporcional ao DANO, não um valor fixo por golpe: com valor fixo a
        /// espada, que bate 3x por segundo, encheria a barra no triplo da velocidade do
        /// martelo pelo mesmo estrago. Por dano, as duas chegam junto — o mesmo princípio
        /// que já equilibra o dano por segundo entre elas.
        /// </summary>
        public static void CreditDamage(GameObject attacker, float damage, bool killed)
        {
            if (attacker == null)
            {
                return;
            }

            var adrenaline = attacker.GetComponent<Adrenaline>();
            if (adrenaline == null)
            {
                return;
            }

            adrenaline.Add(damage * adrenaline.gainPerDamage);

            if (killed)
            {
                adrenaline.Add(adrenaline.gainOnKill);
            }
        }

        private void Awake()
        {
            Current = Cheats.InstantAdrenaline ? max : 0f;
        }

        /// <summary>
        /// Começa com uma fração aleatória da barra, entre zero e <paramref name="maxFraction"/>.
        ///
        /// É o que os inimigos usam. Todos começando em zero fariam as habilidades saírem
        /// todas ao mesmo tempo, uns 25 segundos depois de a sala abrir; sorteando o início,
        /// elas se espalham pela luta e nenhuma sala tem o mesmo ritmo da anterior.
        /// </summary>
        public void RandomizeStart(float maxFraction)
        {
            if (Cheats.InstantAdrenaline)
            {
                return;
            }

            SetCurrent(max * UnityEngine.Random.Range(0f, Mathf.Clamp01(maxFraction)));
        }

        private void Update()
        {
            if (Current < max)
            {
                Add(chargePerSecond * Time.deltaTime);
            }
        }

        /// <summary>Gasta a barra inteira. False se ela ainda não estava cheia.</summary>
        public bool TryConsume()
        {
            if (!IsFull)
            {
                return false;
            }

            // Com o cheat ligado a barra volta cheia na hora, para dar pra disparar a
            // habilidade em sequência enquanto se ajusta o que ela faz.
            SetCurrent(Cheats.InstantAdrenaline ? max : 0f);
            return true;
        }

        private void Add(float amount)
        {
            bool wasFull = IsFull;
            SetCurrent(Current + amount * chargeMultiplier);

            if (!wasFull && IsFull)
            {
                Filled?.Invoke();
            }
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
