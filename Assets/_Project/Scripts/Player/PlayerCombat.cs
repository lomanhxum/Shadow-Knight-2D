using System;
using System.Collections.Generic;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using ActionAdventure2D.Input;
using UnityEngine;

namespace ActionAdventure2D.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TouchGestureDetector gestureDetector;
        [SerializeField] private Transform attackPoint;
        [SerializeField] private LayerMask enemyLayer;
        [SerializeField] private SkillProjectile skillProjectilePrefab;

        [Header("Combo 3 Hits")]
        [SerializeField] private float attackRadius = 0.9f;
        [SerializeField] private int[] comboDamages = { 10, 12, 20 };

        [Header("Slam Attack")]
        [SerializeField] private Vector2 slamBoxSize = new Vector2(3.5f, 1.4f);
        [SerializeField] private int slamDamage = 25;

        [Header("Skill Settings")]
        [SerializeField] private int skillDamage = 25;
        [SerializeField] private float skillCooldown = 4f;

        public event Action<float, float> OnSkillCooldownChanged;

        private PlayerController _controller;
        private ObjectPool<SkillProjectile> _skillPool;
        private float _skillCooldownTimer;
        private int _bonusDamage;

        // Luat chong bug: 1 nhat chem chi gay sat thuong 1 lan cho moi muc tieu
        private readonly HashSet<int> _hitTargets = new HashSet<int>();

        public bool IsSkillReady => _skillCooldownTimer <= 0f;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();

            if (GameManager.Instance != null)
            {
                _bonusDamage = GameManager.Instance.GetBonusAttackDamage();
                skillCooldown = GameManager.Instance.GetSkillCooldown();
            }

            if (skillProjectilePrefab != null)
            {
                _skillPool = new ObjectPool<SkillProjectile>(skillProjectilePrefab, initialSize: 4);
            }
        }

        private void OnEnable()
        {
            _controller.OnAttackStarted += HandleAttackStarted;
            _controller.OnAttackHitFrame += HandleAttackHitFrame;
            _controller.OnSlamLanded += HandleSlamLanded;

            if (gestureDetector != null)
            {
                gestureDetector.OnSkillPressed += HandleSkillPressed;
            }
        }

        private void OnDisable()
        {
            _controller.OnAttackStarted -= HandleAttackStarted;
            _controller.OnAttackHitFrame -= HandleAttackHitFrame;
            _controller.OnSlamLanded -= HandleSlamLanded;

            if (gestureDetector != null)
            {
                gestureDetector.OnSkillPressed -= HandleSkillPressed;
            }
        }

        private void Update()
        {
            if (_skillCooldownTimer > 0f)
            {
                _skillCooldownTimer = Mathf.Max(0f, _skillCooldownTimer - Time.deltaTime);
                OnSkillCooldownChanged?.Invoke(_skillCooldownTimer, skillCooldown);
            }
        }

        private void HandleAttackStarted(int comboStep)
        {
            // Reset danh sach muc tieu da trung o dau moi nhat chem
            _hitTargets.Clear();
            AudioManager.Instance?.PlayAttack();
        }

        private void HandleAttackHitFrame(int comboStep)
        {
            if (attackPoint == null) return;

            int index = Mathf.Clamp(comboStep - 1, 0, comboDamages.Length - 1);
            int damage = comboDamages[index] + _bonusDamage;

            Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, enemyLayer);
            bool hitAny = false;

            foreach (Collider2D col in hits)
            {
                if (!_hitTargets.Add(col.GetInstanceID()))
                {
                    continue;
                }

                if (col.TryGetComponent(out IDamageable damageable))
                {
                    Vector2 knockbackDir = new Vector2(_controller.FacingDirection, 0.2f).normalized;
                    damageable.TakeDamage(damage, knockbackDir);
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                bool isFinisher = comboStep == 3;
                GameFeelManager.Instance?.TriggerHitstop(isFinisher ? 0.06f : 0.035f);
                GameFeelManager.Instance?.TriggerCameraShake(
                    isFinisher ? 0.16f : 0.08f,
                    isFinisher ? 0.18f : 0.08f);
            }
        }

        private void HandleSlamLanded()
        {
            _hitTargets.Clear();

            Vector2 center = (Vector2)transform.position + new Vector2(0f, -0.3f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, slamBoxSize, 0f, enemyLayer);
            bool hitAny = false;

            foreach (Collider2D col in hits)
            {
                if (!_hitTargets.Add(col.GetInstanceID()))
                {
                    continue;
                }

                if (col.TryGetComponent(out IDamageable damageable))
                {
                    float dirX = Mathf.Sign(col.transform.position.x - transform.position.x);
                    if (Mathf.Approximately(dirX, 0f)) dirX = _controller.FacingDirection;

                    damageable.TakeDamage(slamDamage + _bonusDamage, new Vector2(dirX, 0.5f).normalized);
                    hitAny = true;
                }
            }

            AudioManager.Instance?.PlaySlam();
            GameFeelManager.Instance?.TriggerCameraShake(0.2f, hitAny ? 0.25f : 0.15f);
            if (hitAny)
            {
                GameFeelManager.Instance?.TriggerHitstop(0.06f);
            }
        }

        private void HandleSkillPressed()
        {
            if (!IsSkillReady || _skillPool == null || attackPoint == null)
            {
                return;
            }

            // Khong cho tung Skill khi dang Dead, Hurt hoac Dash
            if (_controller.StateMachine.CurrentState == _controller.DeadState
                || _controller.StateMachine.CurrentState == _controller.HurtState
                || _controller.StateMachine.CurrentState == _controller.DashState)
            {
                return;
            }

            _skillCooldownTimer = skillCooldown;
            OnSkillCooldownChanged?.Invoke(_skillCooldownTimer, skillCooldown);

            _controller.PlayAnimation("Attack3");
            AudioManager.Instance?.PlaySkill();

            SkillProjectile projectile = _skillPool.Get(attackPoint.position, Quaternion.identity);
            projectile.Launch(
                _controller.FacingDirection,
                skillDamage + _bonusDamage,
                enemyLayer,
                p => _skillPool.Release(p));
        }

        private void OnDrawGizmosSelected()
        {
            if (attackPoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
            }

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Vector2 slamCenter = (Vector2)transform.position + new Vector2(0f, -0.3f);
            Gizmos.DrawWireCube(slamCenter, slamBoxSize);
        }
    }
}
