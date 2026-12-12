using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerIdleState : PlayerBaseState
    {
        public PlayerIdleState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            Player.PlayAnimation("Idle");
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

            if (Mathf.Abs(Player.MoveInput) > 0.01f)
            {
                StateMachine.ChangeState(Player.RunState);
            }
        }

        public override void FixedUpdate()
        {
            Player.SetHorizontalVelocity(0f);
        }
    }
}
