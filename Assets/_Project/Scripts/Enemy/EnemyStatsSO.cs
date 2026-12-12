using UnityEngine;

namespace ActionAdventure2D.Enemy
{
    [CreateAssetMenu(fileName = "NewEnemyStats", menuName = "ActionAdventure2D/Enemy Stats")]
    public class EnemyStatsSO : ScriptableObject
    {
        [Header("Core Stats")]
        public string enemyName = "Goblin";
        public int maxHealth = 40;
        public float moveSpeed = 3.2f;
        public int coinReward = 15;

        [Header("Detection & Patrol")]
        public float patrolDistance = 3f;
        public float detectRange = 6f;
        public float attackRange = 1.4f;

        [Header("Combat & FSM Timings")]
        public int attackDamage = 20;
        public float telegraphDuration = 0.45f;
        public float attackDuration = 0.35f;
        public float recoveryDuration = 0.7f;
    }
}
