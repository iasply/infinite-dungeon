using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Abilities
{
    /// <summary>
    /// Tudo que uma habilidade precisa para acontecer, sem conhecer quem a disparou.
    /// É o mesmo arranjo do EnemyAttackContext: o contexto viaja, a estratégia não
    /// guarda estado.
    /// </summary>
    public readonly struct AbilityContext
    {
        /// <summary>Quem usou — vira o "attacker" dos golpes, para não acertar a si mesmo.</summary>
        public readonly GameObject User;

        /// <summary>
        /// Quem roda as corrotinas. Habilidades que acontecem AO LONGO DO TEMPO (a
        /// investida do martelo, o rodopio da espada) precisam de um MonoBehaviour vivo
        /// para isso, e quem usa a habilidade é o único que sabe se ainda existe.
        /// </summary>
        public readonly MonoBehaviour Runner;

        public readonly Vector2 Aim;
        public readonly float TileSize;

        /// <summary>A arma empunhada: é dela que sai o dano base que a habilidade multiplica.</summary>
        public readonly WeaponDefinition Weapon;

        public AbilityContext(GameObject user, MonoBehaviour runner, Vector2 aim, float tileSize,
            WeaponDefinition weapon)
        {
            User = user;
            Runner = runner;
            Aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            TileSize = tileSize;
            Weapon = weapon;
        }

        public Vector2 Position => User.transform.position;
    }

    /// <summary>
    /// A habilidade especial de uma classe de arma, liberada pela barra de adrenalina.
    ///
    /// Mesmo padrão das estratégias de ataque do inimigo: cada uma sabe se executar, e
    /// quem dispara (jogador ou inimigo) não sabe qual é — os dois lados usam as mesmas
    /// habilidades, como já acontece com as armas.
    /// </summary>
    public interface ISpecialAbility
    {
        /// <summary>Nome mostrado na HUD quando a barra enche.</summary>
        string DisplayName { get; }

        void Execute(in AbilityContext context);
    }
}
