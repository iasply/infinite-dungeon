using System;
using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Recurso que limita a frequência de ataques: um ataque só acontece se houver
    /// estamina suficiente (TrySpend), e ela regenera sozinha com o tempo.
    /// Assim como a vida, só se comunica por <see cref="Changed"/>.
    /// </summary>
    public class Stamina : MonoBehaviour, IResource
    {
        [SerializeField] private float max = 100f;
        [SerializeField] private float regenPerSecond = 15f;

        public float Max => max;
        public float Current { get; private set; }

        public event Action<float, float> Changed;

        /// <summary>
        /// Disparado quando <see cref="TrySpend"/> falha por falta de estamina, com o quanto
        /// faltou. É o gancho pro alerta visual da HUD — sem isto, um clique negado não
        /// tinha retorno nenhum além de simplesmente não acontecer.
        /// </summary>
        public event Action<float> Denied;

        private Armor armor;

        private void Awake()
        {
            Current = max;
            armor = GetComponent<Armor>();
        }

        private void Update()
        {
            if (Current >= max)
            {
                return;
            }

            // Lido a cada frame, e nao guardado: trocar de armadura no meio da fase muda
            // o folego na hora, sem ninguem precisar avisar a estamina.
            float regen = regenPerSecond * (armor != null ? armor.StaminaRegenMultiplier : 1f);
            SetCurrent(Current + regen * Time.deltaTime);
        }

        public bool TrySpend(float amount)
        {
            // cheat: o jogador gasta sem custo (a barra fica como está)
            if (ProceduralHappy.Game.Cheats.InfiniteStamina && CompareTag("Player"))
            {
                return true;
            }

            if (Current < amount)
            {
                Denied?.Invoke(amount - Current);
                return false;
            }

            SetCurrent(Current - amount);
            return true;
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
