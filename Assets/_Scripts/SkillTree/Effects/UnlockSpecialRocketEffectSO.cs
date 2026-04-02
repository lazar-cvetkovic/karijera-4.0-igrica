using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "Game/Skill Effects/Unlock Special Rocket", fileName = "UnlockSpecialRocketEffect")]
public class UnlockSpecialRocketEffectSO : SkillEffectSO
{
    [SerializeField] private SpecialRocketSO _rocketSo;

    public override void Apply()
    {
        PlayerStatsManager.Instance.UnlockSpecialRocket(_rocketSo);
    }
}
