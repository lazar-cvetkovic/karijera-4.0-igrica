using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Ammo Refund Chance", fileName = "AmmoRefundChanceEffect")]
public class AmmoRefundChanceEffectSO : SkillEffectSO
{
    [SerializeField, Range(0f, 1f)] private float _chancePerRank = 0.01f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddAmmoRefundChance(_chancePerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddAmmoRefundChance(_chancePerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _chancePerRank * Mathf.Max(0, rank) * 100f;
        return $"Ammo Refund Chance +{total:0.#}%";
    }
}
