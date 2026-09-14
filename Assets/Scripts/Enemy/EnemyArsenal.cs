using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// De onde sai a arma de um inimigo. É o mesmo catálogo do jogador, só que com os
    /// números puxados pra baixo: a arma tem a mesma identidade (um tiro pesado é lento e
    /// dói dos dois lados), mas rende menos na mão do inimigo.
    ///
    /// Os multiplicadores reproduzem o balanceamento que os inimigos já tinham antes das
    /// variações existirem — são a razão entre os números antigos deles e os do jogador.
    /// </summary>
    public static class EnemyArsenal
    {
        /// <summary>
        /// Chance de um inimigo morto largar a arma dele no chão. Vale para todos, com
        /// qualquer arma — a graça é justamente poder encontrar um "pesado" cedo.
        /// </summary>
        public const float DropChance = 0.15f;

        /// <summary>
        /// Chance do último inimigo da última sala da fase — o que encerra o andar.
        /// Bem maior que a normal: é o prêmio de fechar a fase, não mais um sorteio.
        /// </summary>
        public const float LastEnemyDropChance = 0.5f;

        /// <summary>Armadura cai na metade da taxa da arma, seja qual for a taxa da arma.</summary>
        public const float ArmorDropRatio = 0.5f;

        /// <summary>
        /// O quão mais rápido a adrenalina do inimigo enche. Ele não mata ninguém e causa
        /// menos dano que o jogador, então pelas regras normais a habilidade dele quase
        /// nunca sairia — este número é o que garante que o jogador veja a habilidade
        /// acontecendo contra ele.
        /// </summary>
        public const float AdrenalineChargeMultiplier = 1.2f;

        private const float DamageMultiplier = 0.6f;
        private const float CooldownMultiplier = 1.5f;
        private const float StaminaMultiplier = 0.85f;
        private const float ProjectileSpeedMultiplier = 0.6f;

        /// <summary>Uma das 9 armas, já ajustada para inimigo.</summary>
        public static WeaponDefinition RandomWeapon() => ForEnemy(WeaponCatalog.Random());

        /// <summary>
        /// A mesma arma, mais fraca e SEM atordoar nem arremessar: o martelo que trava o
        /// inimigo e a espada que o joga longe são vantagens do jogador. Nas mãos do
        /// inimigo, um jogador travado a cada golpe tiraria o controle dele do jogo.
        /// </summary>
        public static WeaponDefinition ForEnemy(WeaponDefinition weapon) =>
            weapon.Scaled(DamageMultiplier, CooldownMultiplier, StaminaMultiplier, ProjectileSpeedMultiplier,
                keepControlEffects: false);

        /// <summary>
        /// Velocidade de perseguição de quem carrega esta arma. Fica aqui e não na
        /// WeaponDefinition porque é característica do inimigo, não da arma — o jogador
        /// anda sempre na mesma velocidade, com qualquer arma na mão.
        /// </summary>
        public static float ChaseSpeed(WeaponDefinition weapon)
        {
            // Quem ataca de longe não precisa colar no alvo; quem bate em área chega devagar.
            float baseSpeed = weapon.Kind switch
            {
                WeaponKind.Bow => 2f,
                WeaponKind.Hammer => 1.5f,
                _ => 2.8f
            };

            // Arma leve anda mais, arma pesada anda menos: reforça na leitura o que a cor já diz.
            float variantFactor = weapon.Variant switch
            {
                WeaponVariant.Swift => 1.2f,
                WeaponVariant.Heavy => 0.8f,
                _ => 1f
            };

            return baseSpeed * variantFactor;
        }
    }
}
