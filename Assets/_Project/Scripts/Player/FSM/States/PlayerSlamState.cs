using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerSlamState : PlayerBaseState
    {
        private bool _hasLanded;
        private float _recoveryTimer;

        public PlayerSlamState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            _hasLanded = false;
            _recoveryTimer = Player.SlamRecoveryDuration;
            Player.PlayAnimation("Fall");
            Player.Rb.linearVelocity = new Vector2(0f, -Player.SlamSpeed);
        }

        public override void Update()
        {
            if (!_hasLanded)
            {
                if (Player.IsGrounded)
                {
                    _hasLanded = true;
                    Player.Rb.linearVelocity = Vector2.zero;
                    Player.PlayAnimation("Attack3");
                    Player.NotifySlamLanded();
                }

                return;
            }

            _recoveryTimer -= Time.deltaTime;
            if (_recoveryTimer > 0f)
            {
                return;
            }

            if (Mathf.Abs(Player.MoveInput) > 0.01f)
            {
                StateMachine.ChangeState(Player.RunState);
            }
            else
            {
                StateMachine.ChangeState(Player.IdleState);
            }
        }

        public override void FixedUpdate()
        {
            if (!_hasLanded)
            {
                Player.Rb.linearVelocity = new Vector2(0f, -Player.SlamSpeed);
            }
            else
            {
                Player.SetHorizontalVelocity(0f);
            }
        }
    }
}
