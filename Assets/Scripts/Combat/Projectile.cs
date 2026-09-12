using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Objeto arremessado por um ataque de longo alcance (player ou inimigo). Anda em
    /// linha reta até acertar um Health (causa dano e some), esbarrar numa parede sólida,
    /// ou o tempo de vida acabar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile : MonoBehaviour
    {
        private float lifetime;
        private float damage;
        private GameObject attacker;

        public static void Spawn(Vector3 position, Vector2 direction, float speed, float lifetime,
            float damage, GameObject attacker, Color color, float radius = 0.15f)
        {
            var go = new GameObject("Projectile");
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CombatSprites.Circle;
            sr.color = color;
            sr.sortingOrder = 2;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearVelocity = direction * speed;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius;

            go.AddComponent<Projectile>().Init(lifetime, damage, attacker);
        }

        public void Init(float lifetimeSeconds, float damageAmount, GameObject shooter)
        {
            lifetime = lifetimeSeconds;
            damage = damageAmount;
            attacker = shooter;
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject == attacker)
            {
                return; // não acerta quem atirou
            }

            if (other.TryGetComponent(out Health health))
            {
                health.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            if (other.TryGetComponent(out ProjectilePassable _))
            {
                return; // buraco no chão: o tiro passa por cima
            }

            if (!other.isTrigger)
            {
                // parede sólida: o projétil para por aqui.
                Destroy(gameObject);
            }
        }
    }
}
