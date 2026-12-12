using UnityEngine;

namespace ActionAdventure2D.Player.FSM.States
{
    public class PlayerAttackState : PlayerBaseState
    {
        private float _timer;
        private bool _hitTriggered;
        private bool _nextComboQueued;

        public PlayerAttackState(PlayerController player, PlayerStateMachine stateMachine)
            : base(player, stateMachine) { }

        public override void Enter()
        {
            StartCurrentComboSwing();
        }

        public void QueueNextCombo()
        {
            if (Player.ComboStep < 3)
            {
                _nextComboQueued = true;
            }
        }

        public override void Update()
        {
            _timer -= Time.deltaTime;

            // Kich hoat hitbox o khoang giua don chem (tranh danh qua som hoac qua tre)
            if (!_hitTriggered && _timer <= Player.AttackDuration * 0.55f)
            {
                _hitTriggered = true;
                Player.NotifyAttackHitFrame(Player.ComboStep);
            }

            if (_timer > 0f)
            {
                return;
            }

            if (_nextComboQueued && Player.ComboStep < 3)
            {
                Player.AdvanceComboStep();
                StartCurrentComboSwing();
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
            // Giam nhe van toc ngang khi dung chem tren mat dat cho cam giac chac tay
            if (Player.IsGrounded)
            {
                Player.SetHorizontalVelocity(0f);
            }
            else
            {
                Player.SetHorizontalVelocity(Player.MoveInput * Player.MoveSpeed * 0.7f);
            }
        }

        private void StartCurrentComboSwing()
        {
            _timer = Player.AttackDuration;
            _hitTriggered = false;
            _nextComboQueued = false;

            string clipName = Player.ComboStep switch
            {
                2 => "Attack2",
                3 => "Attack3",
                _ => "Attack1"
            };

            Player.PlayAnimation(clipName);
            Player.NotifyAttackStarted(Player.ComboStep);
        }
    }
}
