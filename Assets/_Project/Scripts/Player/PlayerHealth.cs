using System;
using System.Collections;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using UnityEngine;

namespace ActionAdventure2D.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float postHitInvincibleDuration = 0.5f;
        [SerializeField] private float knockbackForce = 6f;

        public event Action<int, int> OnHealthChanged;
        public event Action OnDied;

        private PlayerController _controller;
        private int _currentHealth;
        private bool _isDashInvincible;
        private bool _isPostHitInvincible;

        public int CurrentHealth => _currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsInvincible => _isDashInvincible || _isPostHitInvincible;
        public bool IsDead => _currentHealth <= 0;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();

            if (GameManager.Instance != null)
            {
                maxHealth = GameManager.Instance.GetMaxHealth();
            }

            _currentHealth = maxHealth;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void OnEnable()
        {
            _controller.OnDashStateChanged += HandleDashStateChanged;
        }

        private void OnDisable()
        {
            _controller.OnDashStateChanged -= HandleDashStateChanged;
        }

        private void HandleDashStateChanged(bool isDashing)
        {
            _isDashInvincible = isDashing;
        }

        public void TakeDamage(int amount, Vector2 knockbackDir)
        {
            if (IsDead || IsInvincible || amount <= 0)
            {
                return;
            }

            _currentHealth = Mathf.Max(0, _currentHealth - amount);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            DamagePopup.SpawnDamage(transform.position, amount, isPlayerHit: true);
            AudioManager.Instance?.PlayHurt();

            GameFeelManager.Instance?.TriggerHitstop(0.05f);
            GameFeelManager.Instance?.TriggerCameraShake(0.15f, 0.2f);

            if (_currentHealth <= 0)
            {
                _controller.TriggerDeath();
                OnDied?.Invoke();
                return;
            }

            Vector2 knockback = (knockbackDir.normalized + Vector2.up * 0.35f).normalized * knockbackForce;
            _controller.TriggerHurt(knockback);
            StartCoroutine(PostHitInvincibleRoutine());
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;

            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            DamagePopup.SpawnHeal(transform.position, amount);
        }

        private IEnumerator PostHitInvincibleRoutine()
        {
            _isPostHitInvincible = true;
            yield return new WaitForSeconds(postHitInvincibleDuration);
            _isPostHitInvincible = false;
        }
    }
}
