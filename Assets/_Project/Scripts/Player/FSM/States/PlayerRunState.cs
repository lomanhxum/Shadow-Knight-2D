using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerRunState : PlayerBaseState
    {
        public PlayerRunState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            Player.PlayAnimation("Run");
        }

        public override void Update()
        {
            if (Player.TryConsumeJump())
            {
                StateMachine.ChangeState(Player.AirState);
                return;
            }

            if (!Player.IsGrounded)
            {
                StateMachine.ChangeState(Player.AirState);
                return;
            }

            if (Mathf.Abs(Player.MoveInput) <= 0.01f)
            {
                StateMachine.ChangeState(Player.IdleState);
            }
        }

        public override void FixedUpdate()
        {
            Player.SetHorizontalVelocity(Player.MoveInput * Player.MoveSpeed);
        }
    }
}
