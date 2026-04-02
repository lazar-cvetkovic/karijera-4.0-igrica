using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class ResourceElementUI : MonoBehaviour
{
    [SerializeField] CounterTextAnimation _resourceAmount;

    public void SetResourceAmount(int amount)
    {
        _resourceAmount.SetValueAndAnimateInt(amount);
    }
}