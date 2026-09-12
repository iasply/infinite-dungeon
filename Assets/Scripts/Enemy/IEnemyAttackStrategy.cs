using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Define COMO um inimigo persegue e entrega o golpe — uma estratégia por forma de
    /// ataque, não por arma. O EnemyCombat só delega pra ela.
    ///
    /// Os números (dano, cadência, estamina, alcance) não moram aqui: vêm da
    /// <see cref="WeaponDefinition"/> que o inimigo empunha. Arma nova com números novos
    /// não precisa de estratégia nova; só uma forma de ataque nova precisa.
    /// </summary>
    public interface IEnemyAttackStrategy
    {
        /// <summary>Se true, o inimigo se aproxima do player enquanto estiver fora do alcance de engajamento.</summary>
        bool ChasesPlayer { get; }

        /// <summary>Distância a partir da qual o inimigo tenta agir (perseguir e/ou atacar).</summary>
        float GetEngageRange(WeaponDefinition weapon, float tileSize, float detectionRange);

        /// <summary>Executa o ataque de fato (golpe corpo a corpo ou projétil).</summary>
        void Execute(in EnemyAttackContext context, WeaponDefinition weapon);
    }
}
