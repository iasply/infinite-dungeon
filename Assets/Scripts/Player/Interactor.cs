using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Player
{
    /// <summary>
    /// O E do jogador: em cima de alguma coisa, aperta E e algo acontece. Também publica
    /// o que está ao alcance, para a HUD mostrar a ficha antes de ele decidir.
    ///
    /// Não sabe o que é arma, armadura ou saída de fase. Cada coisa é um
    /// <see cref="IInteractable"/> que sabe se descrever e o que fazer; este componente só
    /// empunha o <see cref="IEquipmentHolder"/> e manda ela agir. Um tipo novo não toca
    /// nada aqui — foi assim que o portal passou a usar a mesma ficha das armas.
    ///
    /// Quem descobre a proximidade é a COISA: o trigger dela avisa pelo InteractionChannel,
    /// e aqui só se mantém a lista de quem está por perto. Nada de varrer o chão por frame.
    /// O E é lido num componente só — com várias coisas ao alcance, vários componentes
    /// disputando a mesma tecla agiriam todos no mesmo frame.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class Interactor : MonoBehaviour, IInteractionProbe, IEquipmentHolder
    {
        private PlayerCombat combat;
        private Armor armor;

        /// <summary>Itens ao alcance, em ordem de chegada. O último a entrar é o ativo.</summary>
        private readonly List<IInteractable> inRange = new List<IInteractable>();

        public InteractionOffer? CurrentOffer { get; private set; }

        public event Action<InteractionOffer?> OfferChanged;

        private IInteractable Active => inRange.Count > 0 ? inRange[inRange.Count - 1] : null;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            armor = GetComponent<Armor>();
        }

        private void OnEnable()
        {
            InteractionChannel.PlayerEntered += OnEntered;
            InteractionChannel.PlayerExited += OnExited;
        }

        private void OnDisable()
        {
            InteractionChannel.PlayerEntered -= OnEntered;
            InteractionChannel.PlayerExited -= OnExited;

            inRange.Clear();
            PublishOffer();
        }

        private void Update()
        {
            IInteractable active = Active;
            if (active == null || Keyboard.current == null || ProceduralHappy.Game.PauseMenu.IsPaused)
            {
                return;
            }

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                active.Use(this);
            }
            else if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                active.UseAlternate(this);
            }
            else
            {
                return;
            }

            // o item do chão mudou: a ficha tem que passar a mostrar a troca de volta
            PublishOffer();
        }

        private void OnEntered(IInteractable item)
        {
            if (item == null || inRange.Contains(item))
            {
                return;
            }

            inRange.Add(item);
            PublishOffer();
        }

        private void OnExited(IInteractable item)
        {
            if (inRange.Remove(item))
            {
                PublishOffer();
            }
        }

        private void PublishOffer()
        {
            IInteractable active = Active;

            CurrentOffer = active?.Describe(this);
            OfferChanged?.Invoke(CurrentOffer);
        }

        // --- IEquipmentHolder: o que o item precisa saber do jogador -------------------

        public GameObject Owner => gameObject;

        public WeaponDefinition WeaponOfKind(WeaponKind kind) => combat.GetWeapon(kind);

        public WeaponDefinition SwapWeapon(WeaponDefinition incoming) => combat.SwapWeapon(incoming);

        public ArmorDefinition WornArmor => armor != null ? armor.Current : null;

        public ArmorDefinition SwapArmor(ArmorDefinition incoming) =>
            armor != null ? armor.Swap(incoming) : incoming;
    }
}
