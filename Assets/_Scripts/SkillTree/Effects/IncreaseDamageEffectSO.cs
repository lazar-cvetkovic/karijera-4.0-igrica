using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Damage", fileName = "IncreaseDamageEffect")]
public class IncreaseDamageEffectSO : SkillEffectSO
{
    [SerializeField] private float _damageIncrease = 1f;

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusDamage(_damageIncrease);
    }

    public override void Revert()
    {
        PlayerStatsManager.Instance.AddBonusDamage(-_damageIncrease);
    }
}
