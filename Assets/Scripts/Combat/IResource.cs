using System;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Recurso numérico que avisa quando muda (vida, estamina, ...). A HUD escuta esta
    /// interface e não conhece Health nem Stamina: para um recurso novo aparecer na
    /// tela basta implementar isto e registrá-lo na HUD.
    /// </summary>
    public interface IResource
    {
        float Current { get; }
        float Max { get; }

        /// <summary>Disparado sempre que Current ou Max mudam. (current, max)</summary>
        event Action<float, float> Changed;
    }
}
