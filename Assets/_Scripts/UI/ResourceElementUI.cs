using TMPro;
using UnityEngine;

public class ResourceElementUI : MonoBehaviour
{
    [SerializeField] CounterTextAnimation _resourceAmount;

    public void SetResourceAmount(int amount)
    {
        _resourceAmount.SetValueAndAnimateInt(amount);
    }
}