using System;
using System.Collections.Generic;
using ActionAdventure2D.Core;
using UnityEngine;

namespace ActionAdventure2D.Combat
{
    public class SkillProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 16f;
        [SerializeField] private float lifetime = 1.2f;
        [SerializeField] private float hitRadius = 0.6f;

        private int _direction = 1;
        private int _damage = 25;
        private LayerMask _enemyLayer;
        private Action<SkillProjectile> _onRelease;
        private Animator _animator;
        private float _timer;

        // Dam bao 1 luong kiem khi chi gay sat thuong 1 lan cho moi muc tieu no xuyen qua
        private readonly HashSet<int> _hitTargets = new HashSet<int>();

        private void Awake()
        {
            _animator = GetComponent<Animator>();

            // Dam bao kiem khi KHONG bao gio va cham vat ly day quai di
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.isTrigger = true;
            }
        }

        public void Launch(int direction, int damage, LayerMask enemyLayer, Action<SkillProjectile> onRelease)
        {
            _direction = direction >= 0 ? 1 : -1;
            _damage = damage;
            _enemyLayer = enemyLayer;
            _onRelease = onRelease;
            _timer = lifetime;
            _hitTargets.Clear();

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _direction;
            transform.localScale = scale;

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.Play(0, 0, 0f);
            }
        }

        private void Update()
        {
            transform.Translate(Vector3.right * (_direction * speed * Time.deltaTime), Space.World);

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitRadius, _enemyLayer);
            foreach (Collider2D hit in hits)
            {
                if (!_hitTargets.Add(hit.GetInstanceID()))
                {
                    continue;
                }

                if (hit.TryGetComponent(out IDamageable damageable))
                {
                    // Vector2.zero de kiem khi xuyen qua gay sat thuong ma khong day quai văng di
                    damageable.TakeDamage(_damage, Vector2.zero);
                    GameFeelManager.Instance?.TriggerHitstop(0.03f);
                    GameFeelManager.Instance?.TriggerCameraShake(0.1f, 0.12f);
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
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, hitRadius);
        }
    }
}
