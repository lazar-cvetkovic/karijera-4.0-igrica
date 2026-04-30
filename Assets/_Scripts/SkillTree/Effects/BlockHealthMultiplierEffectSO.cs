using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Block Health Multiplier", fileName = "BlockHealthMultiplierEffect")]
public class BlockHealthMultiplierEffectSO : SkillEffectSO
{
    [SerializeField, Range(-1f, 0f)] private float _healthFractionPerRank = -0.05f;

    public override void ApplyRank(int rankApplied)
    {
        PlayerStatsManager.Instance.AddBlockHealthMultiplier(_healthFractionPerRank);
    }

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBlockHealthMultiplier(_healthFractionPerRank);
    }

    public override string FormatPreview(int rank)
    {
        float total = _healthFractionPerRank * Mathf.Max(0, rank) * 100f;
        return $"Block Health {total:0.#}%";
    }
}
