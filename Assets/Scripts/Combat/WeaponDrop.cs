using System;
using UnityEngine;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A arma de um inimigo morto, caída no chão. Ícone (<see cref="WeaponIconSprite"/>) na
    /// cor da arma — a mesma forma do corpo do inimigo que a carregava e a mesma cor do
    /// flash do golpe.
    ///
    /// A arma guardada aqui é a do CATÁLOGO, não a versão enfraquecida que o inimigo
    /// empunhava: na sua mão ela rende o que renderia se fosse sua desde o começo. Sem
    /// isso todo drop seria um downgrade e pegar arma não faria sentido.
    /// </summary>
    public class WeaponDrop : PickupDrop
    {
        private const float Size = 0.42f;
        private const float SpinDegreesPerSecond = 45f;

        private SpriteRenderer icon;

        public WeaponDefinition Weapon { get; private set; }

        /// <summary>Disparado quando a arma guardada muda (o jogador trocou pela dele).</summary>
        public event Action<WeaponDrop> WeaponSwapped;

        /// <summary>
        /// Disparado quando o item sai do chão sem deixar nada no lugar — o jogador
        /// tinha o espaço daquela forma vazio e só o preencheu.
        ///
        /// Quem destrói é a sala, não o item: é ela que mantém a lista do que está no chão,
        /// e um item que se destruísse sozinho continuaria nessa lista e reapareceria na
        /// próxima vez que o jogador entrasse aqui.
        /// </summary>
        public event Action<WeaponDrop> Taken;

        public static WeaponDrop Spawn(Transform parent, Vector3 localPosition, WeaponDefinition weapon)
        {
            var go = new GameObject($"Drop_{weapon.Kind}_{weapon.Variant}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            CreateBacking(go.transform, Size * 1.5f);

            var iconObject = new GameObject("Icon", typeof(SpriteRenderer));
            iconObject.transform.SetParent(go.transform, false);
            iconObject.transform.localScale = Vector3.one * Size;
            var iconRenderer = iconObject.GetComponent<SpriteRenderer>();
            iconRenderer.sprite = WeaponIconSprite.Flat(weapon.Kind);
            iconRenderer.sortingOrder = 4;

            var drop = go.AddComponent<WeaponDrop>();
            drop.icon = iconRenderer;
            drop.SetWeapon(weapon);
            drop.InitializeDrop();

            return drop;
        }

        public override InteractionOffer Describe(IEquipmentHolder holder)
        {
            string stats = Weapon.IsRanged
                ? $"dano {Weapon.Damage:0}   ·   {Weapon.Cooldown:0.00}s   ·   {Weapon.StaminaCost:0} est   ·   flecha {Weapon.ProjectileSpeed:0.#}"
                : $"dano {Weapon.Damage:0}   ·   {Weapon.Cooldown:0.00}s   ·   {Weapon.StaminaCost:0} est   ·   {Weapon.ReachTiles:0} blocos";

            WeaponDefinition inHand = holder.WeaponOfKind(Weapon.Kind);
            string action = (inHand != null ? $"[E]  trocar pelo seu {inHand.DisplayName}" : "[E]  equipar")
                            + "   ·   [F]  guardar no inventário";

            return new InteractionOffer(Weapon.DisplayName, Weapon.Tint, stats, action,
                WeaponIconSprite.Flat(Weapon.Kind));
        }

        public override void Use(IEquipmentHolder holder)
        {
            WeaponDefinition outgoing = holder.SwapWeapon(Weapon);

            if (outgoing == null)
            {
                // O espaço estava vazio: não houve troca, o item apenas saiu do chão.
                Taken?.Invoke(this);
                return;
            }

            SetWeapon(outgoing);
            WeaponSwapped?.Invoke(this);
        }

        /// <summary>
        /// Guarda a arma direto no acervo, sem equipar. Fica a salvo: a perda por morte só
        /// atinge o que está equipado.
        /// </summary>
        public override void UseAlternate(IEquipmentHolder holder)
        {
            WeaponVault.Store(new[] { Weapon });
            Taken?.Invoke(this);
        }

        private void SetWeapon(WeaponDefinition weapon)
        {
            Weapon = weapon;
            name = $"Drop_{weapon.Kind}_{weapon.Variant}";

            if (icon != null)
            {
                icon.color = weapon.Tint;
            }
        }

        protected override void Update()
        {
            base.Update();

            // o conjunto flutua, mas só o ícone gira — girar o fundo junto viraria um
            // quadrado piscando de tamanho, não um item.
            icon.transform.Rotate(0f, 0f, SpinDegreesPerSecond * Time.deltaTime);
        }

        internal static void CreateBacking(Transform parent, float size)
        {
            var backing = new GameObject("Backing", typeof(SpriteRenderer));
            backing.transform.SetParent(parent, false);
            backing.transform.localScale = Vector3.one * size;

            var renderer = backing.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.color = new Color(0f, 0f, 0f, 0.55f);
            renderer.sortingOrder = 3;
        }
    }
}
