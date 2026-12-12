using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerDeadState : PlayerBaseState
    {
        public PlayerDeadState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            Player.PlayAnimation("Death");
            Player.Rb.linearVelocity = new Vector2(0f, Player.Rb.linearVelocity.y);
        }

        public override void FixedUpdate()
        {
            Player.SetHorizontalVelocity(0f);
        }
    }
}
