using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Unlock Special Rocket", fileName = "UnlockSpecialRocketEffect")]
public class UnlockSpecialRocketEffectSO : SkillEffectSO
{
    [SerializeField] private SpecialRocketSO _rocketSo;

    public override void ApplyRank(int rankApplied)
    {
        Apply();
    }

    public override void Apply()
    {
        if (_rocketSo != null)
            PlayerStatsManager.Instance.UnlockSpecialRocket(_rocketSo);
    }

    public override string FormatPreview(int rank)
    {
        return _rocketSo != null ? $"Unlock: {_rocketSo.DisplayName}" : "Unlock special rocket";
    }
}
