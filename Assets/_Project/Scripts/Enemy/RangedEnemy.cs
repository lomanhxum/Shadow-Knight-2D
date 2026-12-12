using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.Enemy
{
    public class RangedEnemy : EnemyBase
    {
        public enum RangedState
        {
            Hover,
            Telegraph,
            Shoot,
            Recovery,
            Dead
        }

        [Header("Ranged Combat")]
        [SerializeField] private Transform firePoint;
        [SerializeField] private EnemyProjectile projectilePrefab;
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.23f, 0.23f, 1f);
        [SerializeField] private bool aimVertically = false;

        [Header("Hover Movement")]
        [SerializeField] private float hoverAmplitude = 0.25f;
        [SerializeField] private float hoverSpeed = 3f;
        [SerializeField] private float hurtAnimDuration = 0.22f;

        // Pool dung chung trong cung Scene de dan van bay & thu hoi sach se ngay ca khi quai chet
        private static Transform _sharedPoolRoot;
        private static ObjectPool<EnemyProjectile> _sharedPool;
        private static EnemyProjectile _sharedPoolPrefab;

        private RangedState _currentState = RangedState.Hover;
        private Transform _playerTarget;
        private Vector2 _spawnPosition;
        private int _patrolDirection = 1;
        private float _stateTimer;
        private float _hurtAnimTimer;
        private float _hoverPhaseOffset;
        private bool _hasFiredThisAttack;

        public RangedState CurrentState => _currentState;

        protected override void Awake()
        {
            base.Awake();
            _spawnPosition = transform.position;
            _hoverPhaseOffset = Random.Range(0f, Mathf.PI * 2f);

            if (Rb != null)
            {
                Rb.gravityScale = 0f;
            }

            if (playerLayer.value == 0) playerLayer = LayerMask.GetMask("Player");
            if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        }

        private void Start()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                _playerTarget = player.transform;
            }

            EnsureSharedPool();
            EnterState(RangedState.Hover);
        }

        private void Update()
        {
            if (IsDead || stats == null) return;

            if (_hurtAnimTimer > 0f)
            {
                _hurtAnimTimer -= Time.deltaTime;
                if (_hurtAnimTimer <= 0f && _currentState != RangedState.Shoot)
                {
                    PlayAnimation("Idle");
                }
            }

            switch (_currentState)
            {
                case RangedState.Hover:
                    UpdateHover();
                    break;
                case RangedState.Telegraph:
                    UpdateTelegraph();
                    break;
                case RangedState.Shoot:
                    UpdateShoot();
                    break;
                case RangedState.Recovery:
                    UpdateRecovery();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || stats == null) return;

            if (_currentState == RangedState.Hover)
            {
                float targetY = _spawnPosition.y + Mathf.Sin(Time.time * hoverSpeed + _hoverPhaseOffset) * hoverAmplitude;
                float velY = (targetY - transform.position.y) * 5f;
                Rb.linearVelocity = new Vector2(_patrolDirection * stats.moveSpeed * 0.55f, velY);
            }
            else
            {
                float targetY = _spawnPosition.y + Mathf.Sin(Time.time * hoverSpeed + _hoverPhaseOffset) * (hoverAmplitude * 0.5f);
                float velY = (targetY - transform.position.y) * 4f;
                Rb.linearVelocity = new Vector2(0f, velY);
            }
        }

        private void EnterState(RangedState nextState)
        {
            _currentState = nextState;

            switch (nextState)
            {
                case RangedState.Hover:
                    SpriteRenderer.color = DefaultColor;
                    PlayAnimation("Idle");
                    break;

                case RangedState.Telegraph:
                    FacePlayer();
                    _stateTimer = stats.telegraphDuration;
                    PlayAnimation("Idle");
                    break;

                case RangedState.Shoot:
                    SpriteRenderer.color = DefaultColor;
                    FacePlayer();
                    _stateTimer = stats.attackDuration;
                    _hasFiredThisAttack = false;
                    PlayAnimation("Attack");
                    break;

                case RangedState.Recovery:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = stats.recoveryDuration;
                    PlayAnimation("Idle");
                    break;

                case RangedState.Dead:
                    SpriteRenderer.color = DefaultColor;
                    break;
            }
        }

        private void UpdateHover()
        {
            if (CanEngagePlayer())
            {
                EnterState(RangedState.Telegraph);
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

        private void UpdateTelegraph()
        {
            _stateTimer -= Time.deltaTime;
            FacePlayer();

            float pulse = Mathf.PingPong(Time.time * 18f, 1f);
            SpriteRenderer.color = Color.Lerp(DefaultColor, telegraphColor, pulse);

            if (_stateTimer <= 0f)
            {
                EnterState(RangedState.Shoot);
            }
        }

        private void UpdateShoot()
        {
            _stateTimer -= Time.deltaTime;

            if (!_hasFiredThisAttack && _stateTimer <= stats.attackDuration * 0.5f)
            {
                _hasFiredThisAttack = true;
                FireProjectile();
            }

            if (_stateTimer <= 0f)
            {
                EnterState(RangedState.Recovery);
            }
        }

        private void UpdateRecovery()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > 0f) return;

            if (CanEngagePlayer())
            {
                EnterState(RangedState.Telegraph);
            }
            else
            {
                EnterState(RangedState.Hover);
            }
        }

        private void FireProjectile()
        {
            EnsureSharedPool();
            if (_sharedPool == null) return;

            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Vector2 shootDir = new Vector2(FacingDirection, 0f);

            if (aimVertically && _playerTarget != null)
            {
                Vector2 toPlayer = (Vector2)(_playerTarget.position - spawnPos);
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    shootDir = toPlayer.normalized;
                }
            }

            EnemyProjectile bullet = _sharedPool.Get(spawnPos, Quaternion.identity);
            bullet.Launch(shootDir, stats.attackDamage, playerLayer, groundLayer, ReturnBulletToPool);
        }

        private void EnsureSharedPool()
        {
            if (projectilePrefab == null) return;

            if (_sharedPoolRoot == null || _sharedPool == null || _sharedPoolPrefab != projectilePrefab)
            {
                GameObject rootGo = GameObject.Find("EnemyBullets_Pool");
                if (rootGo == null)
                {
                    rootGo = new GameObject("EnemyBullets_Pool");
                }

                _sharedPoolRoot = rootGo.transform;
                _sharedPoolPrefab = projectilePrefab;
                _sharedPool = new ObjectPool<EnemyProjectile>(projectilePrefab, 8, _sharedPoolRoot);
            }
        }

        private static void ReturnBulletToPool(EnemyProjectile bullet)
        {
            if (bullet == null) return;

            if (_sharedPool != null && _sharedPoolRoot != null)
            {
                _sharedPool.Release(bullet);
            }
            else
            {
                bullet.gameObject.SetActive(false);
            }
        }

        protected override void OnHurt(Vector2 knockbackDir)
        {
            if (_currentState == RangedState.Hover || _currentState == RangedState.Recovery)
            {
                base.OnHurt(knockbackDir);
                _hurtAnimTimer = hurtAnimDuration;
            }
        }

        protected override void Die()
        {
            EnterState(RangedState.Dead);
            base.Die();
        }

        private bool CanEngagePlayer()
        {
            if (_playerTarget == null) return false;

            float dist = Vector2.Distance(transform.position, _playerTarget.position);
            if (dist > stats.detectRange) return false;

            // Khong ban khi Player dang dung ngay phia tren buc cao cach xa theo truc Y (neu khong aim doc)
            if (!aimVertically && Mathf.Abs(_playerTarget.position.y - transform.position.y) > 2.2f)
            {
                return false;
            }

            // Kiem tra duong nhin khong bi tuong chan
            Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
            Vector2 toPlayer = (Vector2)_playerTarget.position - origin;
            if (groundLayer.value != 0 && Physics2D.Raycast(origin, toPlayer.normalized, toPlayer.magnitude, groundLayer).collider != null)
            {
                return false;
            }

            return true;
        }

        private void FacePlayer()
        {
            if (_playerTarget == null) return;
            float dx = _playerTarget.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.25f)
            {
                SetFacing(dx > 0f ? 1 : -1);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (stats != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, stats.detectRange);
            }

            if (firePoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(firePoint.position, 0.15f);
            }
        }
    }
}
