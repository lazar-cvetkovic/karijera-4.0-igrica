using TMPro;
using UnityEngine;

public class ResourceElementUI : MonoBehaviour
{
    [SerializeField] TMP_Text _resourceAmount;

    public void SetResourceAmount(int amount)
    {
        _resourceAmount.text = amount.ToString();
    }
}
