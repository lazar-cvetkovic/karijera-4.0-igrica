using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skill Effects/Increase Ammo", fileName = "IncreaseAmmoEffect")]
public class IncreaseAmmoEffectSO : SkillEffectSO
{
    [SerializeField] private int _ammoIncrease = 5;

    public override void Apply()
    {
        PlayerStatsManager.Instance.AddBonusAmmo(_ammoIncrease);
    }

    public override void Revert()
    {
        PlayerStatsManager.Instance.AddBonusAmmo(-_ammoIncrease);
    }
}
