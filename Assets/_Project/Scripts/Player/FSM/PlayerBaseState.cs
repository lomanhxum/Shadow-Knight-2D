using ActionAdventure2D.Core;

namespace ActionAdventure2D.Player.FSM
{
    public abstract class PlayerBaseState : IState
    {
        protected readonly PlayerController Player;
        protected readonly PlayerStateMachine StateMachine;

        protected PlayerBaseState(PlayerController player, PlayerStateMachine stateMachine)
        {
            Player = player;
            StateMachine = stateMachine;
        }

        public virtual void Enter() { }
        public virtual void Update() { }
        public virtual void FixedUpdate() { }
        public virtual void Exit() { }
    }
}
