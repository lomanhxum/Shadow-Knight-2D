using System;
using ActionAdventure2D.Core;
using ActionAdventure2D.Input;
using ActionAdventure2D.Player.FSM;
using ActionAdventure2D.Player.FSM.States;
using ActionAdventure2D.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ActionAdventure2D.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private HoldButton leftButton;
        [SerializeField] private HoldButton rightButton;
        [SerializeField] private TouchGestureDetector gestureDetector;
        [SerializeField] private Transform groundCheck;
        [SerializeField] private LayerMask groundLayer;

        [Header("Movement & Jump")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float jumpForce = 14f;
        [SerializeField] private float groundCheckRadius = 0.15f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.15f;
        [SerializeField] private float dashCooldown = 0.5f;

        [Header("Combat & Slam Timings")]
        [SerializeField] private float attackDuration = 0.28f;
        [SerializeField] private float comboResetTime = 0.8f;
        [SerializeField] private float slamSpeed = 22f;
        [SerializeField] private float slamRecoveryDuration = 0.15f;
        [SerializeField] private float hurtDuration = 0.25f;

        public Rigidbody2D Rb { get; private set; }
        public Animator Animator { get; private set; }
        public float DefaultGravityScale { get; private set; }

        public float MoveSpeed => moveSpeed;
        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float AttackDuration => attackDuration;
        public float SlamSpeed => slamSpeed;
        public float SlamRecoveryDuration => slamRecoveryDuration;
        public float HurtDuration => hurtDuration;

        public float MoveInput { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public int DashDirection { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public int ComboStep { get; private set; } = 1;

        public PlayerStateMachine StateMachine { get; private set; }
        public PlayerIdleState IdleState { get; private set; }
        public PlayerRunState RunState { get; private set; }
        public PlayerAirState AirState { get; private set; }
        public PlayerDashState DashState { get; private set; }
        public PlayerAttackState AttackState { get; private set; }
        public PlayerSlamState SlamState { get; private set; }
        public PlayerHurtState HurtState { get; private set; }
        public PlayerDeadState DeadState { get; private set; }

        // Events cho Buoc 3 (PlayerCombat & PlayerHealth) moc noi theo Observer Pattern
        public event Action<int> OnAttackStarted;
        public event Action<int> OnAttackHitFrame;
        public event Action OnSlamLanded;
        public event Action<bool> OnDashStateChanged;

        private float _coyoteCounter;
        private float _jumpBufferCounter;
        private float _lastDashTime = -999f;
        private float _lastAttackEndTime = -999f;
        private Collider2D _bodyCollider;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Animator = GetComponent<Animator>();
            _bodyCollider = GetComponent<Collider2D>();
            DefaultGravityScale = Rb.gravityScale;

            StateMachine = new PlayerStateMachine();
            IdleState = new PlayerIdleState(this, StateMachine);
            RunState = new PlayerRunState(this, StateMachine);
            AirState = new PlayerAirState(this, StateMachine);
            DashState = new PlayerDashState(this, StateMachine);
            AttackState = new PlayerAttackState(this, StateMachine);
            SlamState = new PlayerSlamState(this, StateMachine);
            HurtState = new PlayerHurtState(this, StateMachine);
            DeadState = new PlayerDeadState(this, StateMachine);
        }

        private void Start()
        {
            StateMachine.Initialize(IdleState);
        }

        private void OnEnable()
        {
            if (gestureDetector == null) return;

            gestureDetector.OnSwipeUp += HandleJumpInput;
            gestureDetector.OnSwipeDown += HandleSlamInput;
            gestureDetector.OnSwipeLeft += HandleSwipeLeftDash;
            gestureDetector.OnSwipeRight += HandleSwipeRightDash;
            gestureDetector.OnDashKeyPressed += HandleFacingDash;
            gestureDetector.OnAttackPressed += HandleAttackInput;
        }

        private void OnDisable()
        {
            if (gestureDetector == null) return;

            gestureDetector.OnSwipeUp -= HandleJumpInput;
            gestureDetector.OnSwipeDown -= HandleSlamInput;
            gestureDetector.OnSwipeLeft -= HandleSwipeLeftDash;
            gestureDetector.OnSwipeRight -= HandleSwipeRightDash;
            gestureDetector.OnDashKeyPressed -= HandleFacingDash;
            gestureDetector.OnAttackPressed -= HandleAttackInput;
        }

        private void Update()
        {
            ReadHorizontalInput();
            CheckGroundAndTimers();
            StateMachine.Update();
        }

        private void FixedUpdate()
        {
            StateMachine.FixedUpdate();
        }

        public void PlayAnimation(string stateName)
        {
            if (Animator != null)
            {
                Animator.Play(stateName, 0, 0f);
            }
        }

        public void SetHorizontalVelocity(float velocityX)
        {
            Rb.linearVelocity = new Vector2(velocityX, Rb.linearVelocity.y);
        }

        public bool TryConsumeJump()
        {
            if (_jumpBufferCounter > 0f && _coyoteCounter > 0f)
            {
                Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, jumpForce);
                _jumpBufferCounter = 0f;
                _coyoteCounter = 0f;
                AudioManager.Instance?.PlayJump();
                return true;
            }

            return false;
        }

        public void AdvanceComboStep()
        {
            ComboStep = ComboStep >= 3 ? 1 : ComboStep + 1;
            _lastAttackEndTime = Time.time;
        }

        public void TriggerHurt(Vector2 knockbackForce)
        {
            if (StateMachine.CurrentState == DeadState || StateMachine.CurrentState == DashState)
            {
                return;
            }

            Rb.linearVelocity = knockbackForce;
            StateMachine.ChangeState(HurtState);
        }

        public void TriggerDeath()
        {
            if (StateMachine.CurrentState == DeadState)
            {
                return;
            }

            StateMachine.ChangeState(DeadState);
        }

        public void NotifyAttackStarted(int comboStep)
        {
            _lastAttackEndTime = Time.time;
            OnAttackStarted?.Invoke(comboStep);
        }

        public void NotifyAttackHitFrame(int comboStep)
        {
            OnAttackHitFrame?.Invoke(comboStep);
        }

        public void NotifySlamLanded()
        {
            OnSlamLanded?.Invoke();
        }

        public void NotifyDashStateChanged(bool isDashing)
        {
            OnDashStateChanged?.Invoke(isDashing);
        }

        private void ReadHorizontalInput()
        {
            float input = 0f;

            if (leftButton != null && leftButton.IsPressed) input -= 1f;
            if (rightButton != null && rightButton.IsPressed) input += 1f;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && Mathf.Approximately(input, 0f))
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input += 1f;
            }

            MoveInput = input;

            // Khong lat huong nhan vat giua luc Dash, Hurt hoac Dead
            if (StateMachine.CurrentState != DashState
                && StateMachine.CurrentState != HurtState
                && StateMachine.CurrentState != DeadState)
            {
                if (MoveInput > 0.01f) SetFacing(1);
                else if (MoveInput < -0.01f) SetFacing(-1);
            }
        }

        private void CheckGroundAndTimers()
        {
            if (_bodyCollider != null)
            {
                Bounds bounds = _bodyCollider.bounds;
                Vector2 boxCenter = new Vector2(bounds.center.x, bounds.min.y - 0.03f);
                Vector2 boxSize = new Vector2(Mathf.Max(0.2f, bounds.size.x - 0.04f), 0.10f);
                IsGrounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
            }
            else if (groundCheck != null)
            {
                IsGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
            }

            if (IsGrounded)
            {
                _coyoteCounter = coyoteTime;
            }
            else
            {
                _coyoteCounter -= Time.deltaTime;
            }

            if (_jumpBufferCounter > 0f)
            {
                _jumpBufferCounter -= Time.deltaTime;
            }
        }

        private void HandleJumpInput()
        {
            if (StateMachine.CurrentState == DeadState || StateMachine.CurrentState == HurtState)
            {
                return;
            }

            _jumpBufferCounter = jumpBufferTime;
        }

        private void HandleSlamInput()
        {
            if (IsGrounded) return;

            if (StateMachine.CurrentState == AirState || StateMachine.CurrentState == AttackState)
            {
                StateMachine.ChangeState(SlamState);
            }
        }

        private void HandleSwipeLeftDash() => TryStartDash(-1);
        private void HandleSwipeRightDash() => TryStartDash(1);
        private void HandleFacingDash() => TryStartDash(FacingDirection);

        private void TryStartDash(int direction)
        {
            // Luat FSM #1: CHO PHEP Dash-Cancel Attack, nhung khong Dash khi dang Dash / Slam / Hurt / Dead
            if (StateMachine.CurrentState == DashState
                || StateMachine.CurrentState == SlamState
                || StateMachine.CurrentState == HurtState
                || StateMachine.CurrentState == DeadState)
            {
                return;
            }

            if (Time.time < _lastDashTime + dashCooldown)
            {
                return;
            }

            _lastDashTime = Time.time;
            DashDirection = direction;
            SetFacing(direction);
            AudioManager.Instance?.PlayDash();
            StateMachine.ChangeState(DashState);
        }

        private void HandleAttackInput()
        {
            // Luat FSM #2: KHOA Attack-Cancel Dash (bao toan i-frame trong 0.15s Dash)
            if (StateMachine.CurrentState == DashState
                || StateMachine.CurrentState == SlamState
                || StateMachine.CurrentState == HurtState
                || StateMachine.CurrentState == DeadState)
            {
                return;
            }

            if (StateMachine.CurrentState == AttackState)
            {
                AttackState.QueueNextCombo();
                return;
            }

            if (Time.time > _lastAttackEndTime + comboResetTime)
            {
                ComboStep = 1;
            }
            else
            {
                ComboStep = ComboStep >= 3 ? 1 : ComboStep + 1;
            }

            StateMachine.ChangeState(AttackState);
        }

        private void SetFacing(int direction)
        {
            if (FacingDirection == direction) return;

            FacingDirection = direction;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * direction;
            transform.localScale = scale;
        }

        private void OnDrawGizmosSelected()
        {
            Collider2D col = _bodyCollider != null ? _bodyCollider : GetComponent<Collider2D>();
            if (col != null)
            {
                Bounds bounds = col.bounds;
                Vector3 boxCenter = new Vector3(bounds.center.x, bounds.min.y - 0.03f, 0f);
                Vector3 boxSize = new Vector3(Mathf.Max(0.2f, bounds.size.x - 0.04f), 0.10f, 0f);
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(boxCenter, boxSize);
                return;
            }

            if (groundCheck == null) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
