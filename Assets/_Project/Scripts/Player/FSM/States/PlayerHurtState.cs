using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerHurtState : PlayerBaseState
    {
        private float _timer;

        public PlayerHurtState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            _timer = Player.HurtDuration;
            Player.PlayAnimation("Hurt");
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
    }
}
