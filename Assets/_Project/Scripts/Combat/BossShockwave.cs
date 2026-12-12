using System;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.Combat
{
    public class BossShockwave : MonoBehaviour
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float lifetime = 3f;
        [SerializeField] private Vector2 hitBoxSize = new Vector2(1.5f, 0.65f);
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask groundLayer;

        private int _direction = -1;
        private int _damage = 20;
        private Action<BossShockwave> _onRelease;
        private float _timer;
        private bool _hasHitPlayer;
        private bool _isReleased;

        private void Awake()
        {
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.isTrigger = true;
            }

            if (playerLayer.value == 0) playerLayer = LayerMask.GetMask("Player");
            if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        }

        public void Launch(
            int direction,
            int damage,
            LayerMask overridePlayerLayer,
            LayerMask overrideGroundLayer,
            Action<BossShockwave> onRelease)
        {
            _direction = direction >= 0 ? 1 : -1;
            _damage = damage;
            if (overridePlayerLayer.value != 0) playerLayer = overridePlayerLayer;
            if (overrideGroundLayer.value != 0) groundLayer = overrideGroundLayer;
            _onRelease = onRelease;
            _timer = lifetime;
            _hasHitPlayer = false;
            _isReleased = false;

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _direction;
            transform.localScale = scale;
        }

        private void Update()
        {
            if (_isReleased) return;

            transform.Translate(Vector3.right * (_direction * speed * Time.deltaTime), Space.World);

            // Dung khi dap vao tuong dau truong (kiem tra mep truoc cua song)
            if (groundLayer.value != 0)
            {
                Vector2 frontCheck = (Vector2)transform.position + new Vector2(_direction * (hitBoxSize.x * 0.45f), 0.1f);
                if (Physics2D.OverlapCircle(frontCheck, 0.18f, groundLayer) != null)
                {
                    ReleaseSelf();
                    return;
                }
            }

            // Quet sat thuong thap sat dat (Single-Hit, co the nhay qua hoac Dash i-frame xuyen song)
            if (!_hasHitPlayer && playerLayer.value != 0)
            {
                Collider2D hit = Physics2D.OverlapBox(transform.position, hitBoxSize, 0f, playerLayer);
                if (hit != null)
                {
                    if (hit.TryGetComponent(out PlayerHealth playerHealth))
                    {
                        if (!playerHealth.IsInvincible && !playerHealth.IsDead)
                        {
                            _hasHitPlayer = true;
                            playerHealth.TakeDamage(_damage, new Vector2(_direction, 0.35f).normalized);
                        }
                    }
                    else if (hit.TryGetComponent(out IDamageable damageable))
                    {
                        _hasHitPlayer = true;
                        damageable.TakeDamage(_damage, new Vector2(_direction, 0.35f).normalized);
                    }
                }
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                ReleaseSelf();
            }
        }

        private void ReleaseSelf()
        {
            if (_isReleased) return;
            _isReleased = true;

            if (_onRelease != null)
            {
                _onRelease.Invoke(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.72f, 0.2f, 1f, 1f);
            Gizmos.DrawWireCube(transform.position, new Vector3(hitBoxSize.x, hitBoxSize.y, 0f));
        }
    }
}
