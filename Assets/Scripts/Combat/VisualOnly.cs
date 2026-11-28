using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Marca um objeto que é só o DESENHO de alguém que mora em outro computador (o avatar
    /// do adversário online). Nada que ele "ataca" causa dano: quem causa dano é o
    /// computador do atacante de verdade. Assim as habilidades rodam inteiras aqui — mesmos
    /// efeitos, mesma animação — sem acertar ninguém duas vezes.
    /// </summary>
    public class VisualOnly : MonoBehaviour
    {
        public static bool Is(GameObject attacker) => attacker != null && attacker.GetComponent<VisualOnly>() != null;
    }
}
