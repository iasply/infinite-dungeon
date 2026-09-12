using System;
using UnityEngine;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// As 3 armaduras do jogo, construídas uma vez e reaproveitadas. Mesmo papel do
    /// WeaponCatalog: fonte única para jogador e inimigo.
    /// </summary>
    public static class ArmorCatalog
    {
        /// <summary>Com o que se começa uma fase: a leve é o "sem armadura" do jogo.</summary>
        public const ArmorClass Starting = ArmorClass.Light;

        private static readonly ArmorDefinition[] All = BuildAll();

        public static int Count => All.Length;

        public static ArmorDefinition Get(ArmorClass armorClass) => All[(int)armorClass];

        public static ArmorDefinition GetAt(int index) => All[index];

        public static ArmorDefinition Random() => All[UnityEngine.Random.Range(0, All.Length)];

        private static ArmorDefinition[] BuildAll()
        {
            var classes = (ArmorClass[])Enum.GetValues(typeof(ArmorClass));
            var result = new ArmorDefinition[classes.Length];

            foreach (ArmorClass armorClass in classes)
            {
                result[(int)armorClass] = Build(armorClass);
            }

            return result;
        }

        private static ArmorDefinition Build(ArmorClass armorClass)
        {
            // Tons de metal, bem longe das cores das armas (roxo/laranja/ciano): a cor de
            // um inimigo diz a arma dele, e a moldura em volta diz a armadura.
            return armorClass switch
            {
                ArmorClass.Light => new ArmorDefinition(armorClass, "Armadura leve",
                    damageReduction: 0.10f,
                    moveSpeedMultiplier: 1.10f,
                    staminaRegenMultiplier: 1.25f,
                    tint: new Color(0.85f, 0.87f, 0.80f)),

                ArmorClass.Heavy => new ArmorDefinition(armorClass, "Armadura pesada",
                    damageReduction: 0.45f,
                    moveSpeedMultiplier: 0.80f,
                    staminaRegenMultiplier: 0.70f,
                    tint: new Color(0.38f, 0.36f, 0.42f)),

                _ => new ArmorDefinition(armorClass, "Armadura equilibrada",
                    damageReduction: 0.25f,
                    moveSpeedMultiplier: 1f,
                    staminaRegenMultiplier: 1f,
                    tint: new Color(0.62f, 0.63f, 0.66f))
            };
        }
    }
}
