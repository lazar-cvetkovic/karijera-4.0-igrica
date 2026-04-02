using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Crit Chance", fileName = "IncreaseCritChanceEffect")]
public class IncreaseCritChanceEffectSO : SkillEffectSO
{
    [SerializeField, Range(0f, 1f)] private float _critChanceIncrease = 0.05f;

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusCritChance(_critChanceIncrease);
    }

    public override void Revert()
    {
        PlayerStatsManager.Instance.AddBonusCritChance(-_critChanceIncrease);
    }
}
