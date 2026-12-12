using System;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.Combat
{
    public class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 9f;
        [SerializeField] private float lifetime = 3f;
        [SerializeField] private float hitRadius = 0.25f;
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask groundLayer;

        private Vector2 _direction = Vector2.left;
        private int _damage = 15;
        private Action<EnemyProjectile> _onRelease;
        private float _timer;
        private bool _isReleased;

        private void Awake()
        {
            // Dam bao dan khong bao gio va cham vat ly day nhan vat
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.isTrigger = true;
            }

            if (playerLayer.value == 0) playerLayer = LayerMask.GetMask("Player");
            if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        }

        public void Launch(
            Vector2 direction,
            int damage,
            LayerMask overridePlayerLayer,
            LayerMask overrideGroundLayer,
            Action<EnemyProjectile> onRelease)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.left;
            _damage = damage;
            if (overridePlayerLayer.value != 0) playerLayer = overridePlayerLayer;
            if (overrideGroundLayer.value != 0) groundLayer = overrideGroundLayer;
            _onRelease = onRelease;
            _timer = lifetime;
            _isReleased = false;
        }

        private void Update()
        {
            if (_isReleased) return;

            transform.Translate((Vector3)(_direction * (speed * Time.deltaTime)), Space.World);

            // 1. Cham tuong/gach da -> tu thu hoi ve ObjectPool (khong bay xuyen tuong)
            if (groundLayer.value != 0 && Physics2D.OverlapCircle(transform.position, hitRadius * 0.75f, groundLayer) != null)
            {
                ReleaseSelf();
                return;
            }

            // 2. Trung Player (bo qua neu Player dang Dash i-frame de luot xuyen dan muot ma)
            if (playerLayer.value != 0)
            {
                Collider2D hit = Physics2D.OverlapCircle(transform.position, hitRadius, playerLayer);
                if (hit != null)
                {
                    if (hit.TryGetComponent(out PlayerHealth playerHealth))
                    {
                        if (!playerHealth.IsInvincible && !playerHealth.IsDead)
                        {
                            float dirX = Mathf.Abs(_direction.x) > 0.01f ? Mathf.Sign(_direction.x) : 1f;
                            playerHealth.TakeDamage(_damage, new Vector2(dirX, 0.25f).normalized);
                            ReleaseSelf();
                            return;
                        }
                    }
                    else if (hit.TryGetComponent(out IDamageable damageable))
                    {
                        damageable.TakeDamage(_damage, _direction);
                        ReleaseSelf();
                        return;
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
            Gizmos.color = new Color(1f, 0.3f, 0.43f, 1f);
            Gizmos.DrawWireSphere(transform.position, hitRadius);
        }
    }
}
