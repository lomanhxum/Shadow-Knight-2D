using UnityEngine;

namespace ActionAdventure2D.Core
{
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "ActionAdventure2D/Upgrade Config")]
    public class UpgradeConfigSO : ScriptableObject
    {
        [Header("Cap Toi Da")]
        public int maxLevel = 5;

        [Header("Max HP")]
        public int baseHp = 100;
        public int hpPerLevel = 20;
        public int hpBaseCost = 60;
        public int hpCostStep = 50;

        [Header("Attack Damage Bonus")]
        public int bonusAttackPerLevel = 4;
        public int attackBaseCost = 70;
        public int attackCostStep = 60;

        [Header("Skill Cooldown Reduction")]
        public float baseSkillCooldown = 4.0f;
        public float cooldownReducePerLevel = 0.4f;
        public float minSkillCooldown = 1.6f;
        public int skillBaseCost = 80;
        public int skillCostStep = 60;

        public int GetUpgradeCost(UpgradeType type, int currentLevel)
        {
            int steps = Mathf.Max(0, currentLevel - 1);
            switch (type)
            {
                case UpgradeType.MaxHealth:
                    return hpBaseCost + steps * hpCostStep;
                case UpgradeType.AttackPower:
                    return attackBaseCost + steps * attackCostStep;
                case UpgradeType.SkillCooldown:
                    return skillBaseCost + steps * skillCostStep;
                default:
                    return 100;
            }
        }

        public int GetMaxHealth(int hpLevel)
        {
            int lv = Mathf.Clamp(hpLevel, 1, maxLevel);
            return baseHp + (lv - 1) * hpPerLevel;
        }

        public int GetBonusAttackDamage(int attackLevel)
        {
            int lv = Mathf.Clamp(attackLevel, 1, maxLevel);
            return (lv - 1) * bonusAttackPerLevel;
        }

        public float GetSkillCooldown(int skillLevel)
        {
            int lv = Mathf.Clamp(skillLevel, 1, maxLevel);
            return Mathf.Max(minSkillCooldown, baseSkillCooldown - (lv - 1) * cooldownReducePerLevel);
        }
    }
}
