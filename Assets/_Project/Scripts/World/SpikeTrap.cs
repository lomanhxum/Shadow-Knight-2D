using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.World
{
    [RequireComponent(typeof(Collider2D))]
    public class SpikeTrap : MonoBehaviour
    {
        [SerializeField] private int damage = 15;

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamagePlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamagePlayer(other);
        }

        private void TryDamagePlayer(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerHealth playerHealth))
            {
                return;
            }

            if (playerHealth.IsInvincible || playerHealth.IsDead)
            {
                return;
            }

            float pushX = Mathf.Sign(other.transform.position.x - transform.position.x);
            if (Mathf.Approximately(pushX, 0f)) pushX = -1f;

            Vector2 knockbackDir = new Vector2(pushX * 0.4f, 1f).normalized;
            playerHealth.TakeDamage(damage, knockbackDir);
        }
    }
}
