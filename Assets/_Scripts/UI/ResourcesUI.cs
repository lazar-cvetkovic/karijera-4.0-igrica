using TMPro;
using UnityEngine;

public class ResourcesUI : MonoBehaviour
{
    [SerializeField] TMP_Text _diamondText;

    private void OnEnable()
    {
        ResourceEvents.DiamondsChanged += SetResourcesText;
    }

    private void OnDisable()
    {
        ResourceEvents.DiamondsChanged -= SetResourcesText;
    }

    private void SetResourcesText(int diamonds)
    {
        _diamondText.text = diamonds.ToString();
    }
}
