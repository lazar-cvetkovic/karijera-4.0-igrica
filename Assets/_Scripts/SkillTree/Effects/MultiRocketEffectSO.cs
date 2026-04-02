using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Multi Rocket", fileName = "MultiRocketEffect")]
public class MultiRocketEffectSO : SkillEffectSO
{
    [SerializeField, Range(0f, 1f)] private float _chanceIncrease = 0.15f;

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddMultiRocketChance(_chanceIncrease);
    }

    public override void Revert()
    {
        PlayerStatsManager.Instance.AddMultiRocketChance(-_chanceIncrease);
    }
}
