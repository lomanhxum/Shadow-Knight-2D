using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.World
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class TreasureChest : MonoBehaviour, IDamageable
    {
        [Header("Rewards")]
        [SerializeField] private int coinReward = 50;
        [SerializeField] private int healAmount = 30;

        [Header("Visual")]
        [SerializeField] private Sprite openedSprite;

        private SpriteRenderer _spriteRenderer;
        private Collider2D _collider;
        private bool _isOpened;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<Collider2D>();
        }

        public void TakeDamage(int amount, Vector2 knockbackDir)
        {
            if (_isOpened)
            {
                return;
            }

            OpenChest();
        }

        private void OpenChest()
        {
            _isOpened = true;

            if (openedSprite != null)
            {
                _spriteRenderer.sprite = openedSprite;
            }

            if (_collider != null)
            {
                _collider.enabled = false;
            }

            LevelSessionManager.Instance?.AddCoins(coinReward);

            PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.Heal(healAmount);
            }

            AudioManager.Instance?.PlayPowerUp();
            GameFeelManager.Instance?.TriggerHitstop(0.03f);
            GameFeelManager.Instance?.TriggerCameraShake(0.08f, 0.08f);

#if UNITY_EDITOR
            Debug.Log($"[TreasureChest] Mo ruong! +{coinReward} Coin, +{healAmount} HP");
#endif
        }
    }
}
