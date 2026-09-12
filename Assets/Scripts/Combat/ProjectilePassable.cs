using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Obstáculo sólido para personagens, mas transparente para projéteis — hoje só os
    /// buracos no chão das salas (RoomTile.Pit). O <see cref="Projectile"/> consulta este
    /// componente antes de se destruir contra um colisor.
    /// </summary>
    public class ProjectilePassable : MonoBehaviour
    {
    }
}
