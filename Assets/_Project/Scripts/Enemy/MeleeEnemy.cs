using System.Collections.Generic;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.Enemy
{
    public class MeleeEnemy : EnemyBase
    {
        public enum EnemyState
        {
            Patrol,
            Chase,
            Telegraph,
            Attack,
            Recovery,
            Dead
        }

        [Header("Combat References")]
        [SerializeField] private Transform attackPoint;
        [SerializeField] private float attackHitRadius = 0.65f;
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.25f, 0.25f, 1f);

        [Header("Navigation / Ledge Safety")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float ledgeCheckForward = 0.65f;
        [SerializeField] private float ledgeCheckDepth = 1.4f;
        [SerializeField] private float wallCheckDistance = 0.65f;
        [SerializeField] private float horizontalDeadzone = 0.35f;
        [SerializeField] private float hurtAnimDuration = 0.22f;

        private EnemyState _currentState = EnemyState.Patrol;
        private Transform _playerTarget;
        private Vector2 _spawnPosition;
        private int _patrolDirection = 1;
        private bool _isHoldingIdleInChase;
        private float _hurtAnimTimer;

        private float _stateTimer;
        private bool _hasDealtDamageThisAttack;
        private readonly HashSet<int> _hitTargets = new HashSet<int>();

        public EnemyState CurrentState => _currentState;

        protected override void Awake()
        {
            base.Awake();
            _spawnPosition = transform.position;

            if (groundLayer.value == 0)
            {
                groundLayer = LayerMask.GetMask("Ground");
            }
        }

        private void Start()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                _playerTarget = player.transform;
            }

            EnterState(EnemyState.Patrol);
        }

        private void Update()
        {
            if (IsDead || stats == null)
            {
                return;
            }

            // Sau khi chay xong clip Hurt (~0.22s), tu dong chuyen lai animation cua state hien tai de khong bi do frame cuoi
            if (_hurtAnimTimer > 0f)
            {
                _hurtAnimTimer -= Time.deltaTime;
                if (_hurtAnimTimer <= 0f)
                {
                    ResumeCurrentStateAnimation();
                }
            }

            switch (_currentState)
            {
                case EnemyState.Patrol:
                    UpdatePatrol();
                    break;
                case EnemyState.Chase:
                    UpdateChase();
                    break;
                case EnemyState.Telegraph:
                    UpdateTelegraph();
                    break;
                case EnemyState.Attack:
                    UpdateAttack();
                    break;
                case EnemyState.Recovery:
                    UpdateRecovery();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || stats == null)
            {
                return;
            }

            if (_currentState == EnemyState.Patrol)
            {
                if (!HasGroundAhead(_patrolDirection) || HasWallAhead(_patrolDirection))
                {
                    _patrolDirection = -_patrolDirection;
                    SetFacing(_patrolDirection);
                }

                Rb.linearVelocity = new Vector2(_patrolDirection * stats.moveSpeed * 0.6f, Rb.linearVelocity.y);
            }
            else if (_currentState == EnemyState.Chase && _playerTarget != null)
            {
                float dx = _playerTarget.position.x - transform.position.x;

                // Deadzone theo truc X: neu Player dung thang tren dau quai -> dung yen Idle, khong giat trai/phai
                if (Mathf.Abs(dx) <= horizontalDeadzone)
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    SetChaseIdleHold(true);
                    return;
                }

                int dirX = dx > 0f ? 1 : -1;
                SetFacing(dirX);

                // Dung lai o mep vuc / tuong thay vi tu chay lao xuong ho bay gai
                if (!HasGroundAhead(dirX) || HasWallAhead(dirX))
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    SetChaseIdleHold(true);
                }
                else
                {
                    SetChaseIdleHold(false);
                    Rb.linearVelocity = new Vector2(dirX * stats.moveSpeed, Rb.linearVelocity.y);
                }
            }
            else
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            }
        }

        private void EnterState(EnemyState nextState)
        {
            _currentState = nextState;
            _isHoldingIdleInChase = false;

            switch (nextState)
            {
                case EnemyState.Patrol:
                    SpriteRenderer.color = DefaultColor;
                    PlayAnimation("Run");
                    break;

                case EnemyState.Chase:
                    SpriteRenderer.color = DefaultColor;
                    PlayAnimation("Run");
                    break;

                case EnemyState.Telegraph:
                    // Dung lai, quay mat ve Player va nhay do bao hieu de nguoi choi vuot Dash ne
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    FacePlayer();
                    _stateTimer = stats.telegraphDuration;
                    PlayAnimation("Idle");
                    break;

                case EnemyState.Attack:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = stats.attackDuration;
                    _hasDealtDamageThisAttack = false;
                    _hitTargets.Clear();
                    PlayAnimation("Attack");
                    break;

                case EnemyState.Recovery:
                    // Nghi mot khoang ngan sau don danh de nguoi choi phan cong
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = stats.recoveryDuration;
                    PlayAnimation("Idle");
                    break;

                case EnemyState.Dead:
                    SpriteRenderer.color = DefaultColor;
                    break;
            }
        }

        private void UpdatePatrol()
        {
            if (IsPlayerWithin(stats.detectRange))
            {
                EnterState(EnemyState.Chase);
                return;
            }

            float offsetFromSpawn = transform.position.x - _spawnPosition.x;
            if (offsetFromSpawn >= stats.patrolDistance)
            {
                _patrolDirection = -1;
            }
            else if (offsetFromSpawn <= -stats.patrolDistance)
            {
                _patrolDirection = 1;
            }

            SetFacing(_patrolDirection);
        }

        private void UpdateChase()
        {
            if (!IsPlayerWithin(stats.detectRange * 1.25f))
            {
                EnterState(EnemyState.Patrol);
                return;
            }

            if (IsPlayerWithin(stats.attackRange) && IsPlayerOnSimilarHeight(1.2f))
            {
                EnterState(EnemyState.Telegraph);
            }
        }

        private void UpdateTelegraph()
        {
            _stateTimer -= Time.deltaTime;

            // Nhap nhay mau do ro rang bao hieu sap chem
            float pulse = Mathf.PingPong(Time.time * 18f, 1f);
            SpriteRenderer.color = Color.Lerp(DefaultColor, telegraphColor, pulse);

            if (_stateTimer <= 0f)
            {
                EnterState(EnemyState.Attack);
            }
        }

        private void UpdateAttack()
        {
            _stateTimer -= Time.deltaTime;

            if (!_hasDealtDamageThisAttack && _stateTimer <= stats.attackDuration * 0.55f)
            {
                _hasDealtDamageThisAttack = true;
                PerformAttackHitCheck();
            }

            if (_stateTimer <= 0f)
            {
                EnterState(EnemyState.Recovery);
            }
        }

        private void UpdateRecovery()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > 0f)
            {
                return;
            }

            if (IsPlayerWithin(stats.detectRange))
            {
                EnterState(EnemyState.Chase);
            }
            else
            {
                EnterState(EnemyState.Patrol);
            }
        }

        private void PerformAttackHitCheck()
        {
            if (attackPoint == null) return;

            Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackHitRadius, playerLayer);
            foreach (Collider2D col in hits)
            {
                if (!_hitTargets.Add(col.GetInstanceID()))
                {
                    continue;
                }

                if (col.TryGetComponent(out IDamageable damageable))
                {
                    Vector2 knockbackDir = new Vector2(FacingDirection, 0.25f).normalized;
                    damageable.TakeDamage(stats.attackDamage, knockbackDir);
                }
            }
        }

        protected override void OnHurt(Vector2 knockbackDir)
        {
            // Khong cat ngang trang thai Telegraph/Attack cua quai de giu nhip ne don
            if (_currentState == EnemyState.Patrol || _currentState == EnemyState.Chase)
            {
                base.OnHurt(knockbackDir);
                _hurtAnimTimer = hurtAnimDuration;

                // Neu bi ban tu xa luc dang Patrol thi quay mat va duoi theo Player
                if (_currentState == EnemyState.Patrol && _playerTarget != null)
                {
                    FacePlayer();
                }
            }
        }

        private void SetChaseIdleHold(bool holdIdle)
        {
            if (_isHoldingIdleInChase == holdIdle) return;

            _isHoldingIdleInChase = holdIdle;
            if (_hurtAnimTimer <= 0f)
            {
                PlayAnimation(holdIdle ? "Idle" : "Run");
            }
        }

        private void ResumeCurrentStateAnimation()
        {
            if (IsDead) return;

            if (_currentState == EnemyState.Patrol)
            {
                PlayAnimation("Run");
            }
            else if (_currentState == EnemyState.Chase)
            {
                PlayAnimation(_isHoldingIdleInChase ? "Idle" : "Run");
            }
        }

        private bool IsPlayerOnSimilarHeight(float maxVerticalDiff)
        {
            if (_playerTarget == null) return false;
            return Mathf.Abs(_playerTarget.position.y - transform.position.y) <= maxVerticalDiff;
        }

        protected override void Die()
        {
            EnterState(EnemyState.Dead);
            base.Die();
        }

        private void FacePlayer()
        {
            if (_playerTarget == null) return;
            float dirX = Mathf.Sign(_playerTarget.position.x - transform.position.x);
            SetFacing((int)dirX);
        }

        private bool HasGroundAhead(int direction)
        {
            if (groundLayer.value == 0) return true;

            Vector2 origin = (Vector2)transform.position + new Vector2(direction * ledgeCheckForward, 0f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, ledgeCheckDepth, groundLayer);
            return hit.collider != null;
        }

        private bool HasWallAhead(int direction)
        {
            if (groundLayer.value == 0) return false;

            Vector2 origin = (Vector2)transform.position + new Vector2(0f, -0.15f);
            RaycastHit2D hit = Physics2D.Raycast(origin, new Vector2(direction, 0f), wallCheckDistance, groundLayer);
            return hit.collider != null;
        }

        private bool IsPlayerWithin(float range)
        {
            if (_playerTarget == null) return false;
            return Vector2.Distance(transform.position, _playerTarget.position) <= range;
        }

        private void OnDrawGizmosSelected()
        {
            if (stats != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position, stats.detectRange);

                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, stats.attackRange);
            }

            if (attackPoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(attackPoint.position, attackHitRadius);
            }
        }
    }
}
