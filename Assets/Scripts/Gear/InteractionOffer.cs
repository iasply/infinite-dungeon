using System;
using UnityEngine;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// O que a ficha da HUD mostra sobre o que está ao alcance, já em forma de texto. A
    /// HUD não sabe se aquilo é arma, armadura ou a saída da fase — só desenha nome, cor,
    /// detalhes e a ação. É o que permite a MESMA ficha servir para tudo.
    ///
    /// A ação vem pronta (e não montada pela HUD) porque cada coisa tem a sua: uma arma
    /// diz "trocar pelo seu Arco leve", o portal diz "encerrar o andar".
    /// </summary>
    public readonly struct InteractionOffer
    {
        public readonly string Name;
        public readonly Color Tint;
        public readonly string Details;
        public readonly string Action;

        /// <summary>
        /// Forma do ícone na ficha — losango de arma, anel de armadura, etc. Antes disto o
        /// quadrado colorido era só um placeholder pra arte que não existia; agora a forma
        /// já é a identidade, e a ficha mostra a mesma silhueta que o item tem no chão.
        /// </summary>
        public readonly Sprite Icon;

        public InteractionOffer(string name, Color tint, string details, string action, Sprite icon)
        {
            Name = name;
            Tint = tint;
            Details = details;
            Action = action;
            Icon = icon;
        }
    }

    /// <summary>
    /// Quem sabe dizer se há algo ao alcance agora. A HUD escuta isto para mostrar a
    /// ficha — mesmo arranjo do IResource: ela nunca conhece o componente do jogador.
    /// </summary>
    public interface IInteractionProbe
    {
        /// <summary>Null quando não há nada ao alcance.</summary>
        InteractionOffer? CurrentOffer { get; }

        event Action<InteractionOffer?> OfferChanged;
    }
}
