using TMPro;
using UnityEngine;

public class ResourcesUI : MonoBehaviour
{
    [SerializeField] ResourceElementUI _diamondResource;
    [SerializeField] ResourceElementUI _amethystsResource;
    [SerializeField] ResourceElementUI _emeraldsResource;
    [SerializeField] ResourceElementUI _goldResource;
    [SerializeField] ResourceElementUI _rubiesResource;
    [SerializeField] ResourceElementUI _silverResource;

    private void OnEnable()
    {
        ResourceEvents.ResourcesChanged += SetResourcesText;
    }

    private void OnDisable()
    {
        ResourceEvents.ResourcesChanged -= SetResourcesText;
    }

    private void SetResourcesText(ResourcesData resources)
    {
        _diamondResource.SetResourceAmount(resources.Diamonds);
        _amethystsResource.SetResourceAmount(resources.Amethyst);
        _emeraldsResource.SetResourceAmount(resources.Emerald);
        _goldResource.SetResourceAmount(resources.Gold);
        _rubiesResource.SetResourceAmount(resources.Ruby);
        _silverResource.SetResourceAmount(resources.Silver);
    }
}
