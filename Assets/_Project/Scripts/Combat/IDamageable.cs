using UnityEngine;

namespace ActionAdventure2D.Combat
{
    public interface IDamageable
    {
        void TakeDamage(int amount, Vector2 knockbackDir);
    }
}
