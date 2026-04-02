using UnityEngine;

public class AmmoAmountUI : MonoBehaviour
{
    [SerializeField] CounterTextAnimation _ammoAmountText;

    private void OnEnable()
    {
        GameEvents.AmmoChanged += ChangeAmmoUI;
    }

    private void OnDisable()
    {
        GameEvents.AmmoChanged -= ChangeAmmoUI;
    }

    private void ChangeAmmoUI(int amount)
    {
        _ammoAmountText.SetValueAndAnimateInt(amount);
    }
}