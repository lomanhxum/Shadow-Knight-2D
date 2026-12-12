using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerAirState : PlayerBaseState
    {
        private bool _playingJumpAnim;

        public PlayerAirState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            UpdateAirAnimation(force: true);
        }

        public override void Update()
        {
            // Cho phep nhay trong khoang Coyote Time ngay sau khi vua roi khoi mep dat
            Player.TryConsumeJump();

            UpdateAirAnimation(force: false);

            if (Player.IsGrounded && Player.Rb.linearVelocity.y <= 0.05f)
            {
                if (Mathf.Abs(Player.MoveInput) > 0.01f)
                {
                    StateMachine.ChangeState(Player.RunState);
                }
                else
                {
                    StateMachine.ChangeState(Player.IdleState);
                }
            }
        }

        public override void FixedUpdate()
        {
            Player.SetHorizontalVelocity(Player.MoveInput * Player.MoveSpeed);
        }

        private void UpdateAirAnimation(bool force)
        {
            bool shouldPlayJump = Player.Rb.linearVelocity.y > 0.1f;
            if (!force && shouldPlayJump == _playingJumpAnim)
            {
                return;
            }

            _playingJumpAnim = shouldPlayJump;
            Player.PlayAnimation(_playingJumpAnim ? "Jump" : "Fall");
        }
    }
}
