using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Ammo", fileName = "IncreaseAmmoEffect")]
public class IncreaseAmmoEffectSO : SkillEffectSO
{
    [FormerlySerializedAs("_ammoIncrease")]
    [SerializeField] private int _ammoPerRank = 5;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBonusAmmo(_ammoPerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusAmmo(_ammoPerRank);
    }

    public override string FormatPreview(int rank)
    {
        int total = _ammoPerRank * Mathf.Max(0, rank);
        return $"Max Ammo +{total}";
    }
}
