using System;
using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Borda da sala que liga a outra sala. Enquanto trancada (sala não limpa), o
    /// colisor é sólido — se comporta como uma parede. Destrancada, vira trigger e avisa
    /// quem estiver escutando (o LevelRuntime) a direção pela qual o jogador entrou.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RoomDoor : MonoBehaviour
    {
        public Vector2Int Direction { get; set; }
        public event Action<Vector2Int> PlayerEntered;

        private Collider2D col;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
        }

        public void SetLocked(bool locked)
        {
            col.isTrigger = !locked;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                PlayerEntered?.Invoke(Direction);
            }
        }
    }
}
