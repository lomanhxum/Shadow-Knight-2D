using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerDashState : PlayerBaseState
    {
        private float _timer;

        public PlayerDashState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            _timer = Player.DashDuration;
            Player.Rb.gravityScale = 0f;
            Player.Rb.linearVelocity = new Vector2(Player.DashDirection * Player.DashSpeed, 0f);
            Player.PlayAnimation("Roll");
            Player.NotifyDashStateChanged(true);
        }

        public override void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            if (!Player.IsGrounded)
            {
                StateMachine.ChangeState(Player.AirState);
            }
            else if (Mathf.Abs(Player.MoveInput) > 0.01f)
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
            Player.Rb.linearVelocity = new Vector2(Player.DashDirection * Player.DashSpeed, 0f);
        }

        public override void Exit()
        {
            Player.Rb.gravityScale = Player.DefaultGravityScale;
            Player.SetHorizontalVelocity(0f);
            Player.NotifyDashStateChanged(false);
        }
    }
}
