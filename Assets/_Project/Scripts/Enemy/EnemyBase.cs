using System.Collections;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using UnityEngine;

namespace ActionAdventure2D.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Base Settings")]
        [SerializeField] protected EnemyStatsSO stats;
        [SerializeField] private float knockbackForce = 4f;
        [SerializeField] private float hitFlashDuration = 0.1f;
        [SerializeField] private float deathDestroyDelay = 0.7f;

        protected Rigidbody2D Rb;
        protected SpriteRenderer SpriteRenderer;
        protected Animator Animator;
        protected Color DefaultColor;

        protected int CurrentHealth;
        protected int FacingDirection = 1;
        public bool IsDead { get; protected set; }

        private Coroutine _hitFlashRoutine;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            SpriteRenderer = GetComponent<SpriteRenderer>();
            Animator = GetComponent<Animator>();
            DefaultColor = SpriteRenderer.color;

            CurrentHealth = stats != null ? stats.maxHealth : 40;
        }

        public virtual void TakeDamage(int amount, Vector2 knockbackDir)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            DamagePopup.SpawnDamage(transform.position, amount, isPlayerHit: false);
            TriggerHitFlash();

            if (CurrentHealth <= 0)
            {
                Die();
                return;
            }

            AudioManager.Instance?.PlayHurt();
            OnHurt(knockbackDir);
        }

        protected virtual void OnHurt(Vector2 knockbackDir)
        {
            Rb.linearVelocity = new Vector2(knockbackDir.x * knockbackForce, Rb.linearVelocity.y);
            PlayAnimation("Hurt");
        }

        protected virtual void Die()
        {
            if (IsDead) return;

            IsDead = true;
            Rb.linearVelocity = Vector2.zero;
            Rb.simulated = false;

            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.enabled = false;
            }

            SpriteRenderer.color = DefaultColor;
            PlayAnimation("Death");
            AudioManager.Instance?.PlayEnemyDie();

            int reward = stats != null ? stats.coinReward : 10;
            LevelSessionManager.Instance?.RegisterEnemyKill(reward);

            Destroy(gameObject, deathDestroyDelay);
        }

        protected void PlayAnimation(string clipName)
        {
            if (Animator != null)
            {
                Animator.Play(clipName, 0, 0f);
            }
        }

        protected virtual void SetFacing(int direction)
        {
            if (direction == 0 || FacingDirection == direction) return;

            FacingDirection = direction > 0 ? 1 : -1;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * FacingDirection;
            transform.localScale = scale;
        }

        private void TriggerHitFlash()
        {
            if (_hitFlashRoutine != null)
            {
                StopCoroutine(_hitFlashRoutine);
            }

            _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            SpriteRenderer.color = Color.white;
            yield return new WaitForSeconds(hitFlashDuration);

            if (!IsDead)
            {
                SpriteRenderer.color = DefaultColor;
            }

            _hitFlashRoutine = null;
        }
    }
}
