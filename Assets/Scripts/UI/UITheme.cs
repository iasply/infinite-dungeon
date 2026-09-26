using UnityEngine;

namespace ProceduralHappy.UI
{
    /// <summary>
    /// Paleta única do jogo. Antes cada tela (menu, HUD, arsenal) tinha suas próprias
    /// constantes de cor espalhadas e repetidas; mudar o "azul do destaque" significava
    /// caçar o valor em três arquivos diferentes. Daqui em diante é um número só.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Background = new Color(0.07f, 0.08f, 0.11f, 1f);
        public static readonly Color Panel = new Color(0.10f, 0.11f, 0.15f, 0.97f);
        public static readonly Color PanelAlt = new Color(1f, 1f, 1f, 0.06f);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.8f);

        public static readonly Color Accent = new Color(0.25f, 0.6f, 0.95f);
        public static readonly Color Danger = new Color(0.85f, 0.22f, 0.22f);
        public static readonly Color Success = new Color(0.35f, 0.85f, 0.4f);
        public static readonly Color Warning = new Color(0.95f, 0.75f, 0.2f);

        public static readonly Color TextPrimary = Color.white;
        public static readonly Color TextSecondary = new Color(1f, 1f, 1f, 0.6f);
        public static readonly Color TextDisabled = new Color(1f, 1f, 1f, 0.3f);

        public static readonly Color Health = new Color(0.82f, 0.18f, 0.2f);
        public static readonly Color HealthCritical = new Color(0.95f, 0.22f, 0.2f);
        public static readonly Color Stamina = new Color(0.2f, 0.65f, 0.85f);
        public static readonly Color Adrenaline = new Color(0.95f, 0.78f, 0.2f);

        /// <summary>
        /// Vermelho normal acima de 25%; abaixo disso, pulsa entre vermelho crítico e âmbar.
        /// Fonte única usada tanto pela barra de vida da HUD quanto pela de mundo dos
        /// inimigos, pra vida baixa significar a mesma coisa nas duas.
        /// </summary>
        public static Color HealthColor(float fraction)
        {
            if (fraction > 0.25f)
            {
                return Health;
            }

            return Color.Lerp(HealthCritical, Warning, Mathf.PingPong(Time.time * 3f, 1f));
        }
    }
}
