using UnityEngine;

public class ResourceManager : SingletonPersistent<ResourceManager>
{
    private int _diamonds = 0;
    private int _amethysts = 0;
    private int _emeralds = 0;
    private int _gold = 0;
    private int _rubies = 0;
    private int _silver = 0;

    public void AddResource(ResourceType resourceType, int amount)
    {
        switch (resourceType)
        {
            case ResourceType.Diamond: _diamonds += amount; break;
            case ResourceType.Amethyst: _amethysts += amount; break;
            case ResourceType.Emerald: _emeralds += amount; break;
            case ResourceType.Gold: _gold += amount; break;
            case ResourceType.Ruby: _rubies += amount; break;
            case ResourceType.Silver: _silver += amount; break;
        }

        CallResourcesChangedEvent();
    }

    public int GetBalance(ResourceType resourceType)
    {
        return resourceType switch
        {
            ResourceType.Diamond => _diamonds,
            ResourceType.Amethyst => _amethysts,
            ResourceType.Emerald => _emeralds,
            ResourceType.Gold => _gold,
            ResourceType.Ruby => _rubies,
            ResourceType.Silver => _silver,
            _ => 0
        };
    }

    public void Spend(ResourceType resourceType, int amount)
    {
        switch (resourceType)
        {
            case ResourceType.Diamond: _diamonds -= amount; break;
            case ResourceType.Amethyst: _amethysts -= amount; break;
            case ResourceType.Emerald: _emeralds -= amount; break;
            case ResourceType.Gold: _gold -= amount; break;
            case ResourceType.Ruby: _rubies -= amount; break;
            case ResourceType.Silver: _silver -= amount; break;
        }

        CallResourcesChangedEvent();
    }

    private void CallResourcesChangedEvent()
    {
        var resources = new ResourcesData(_diamonds, _amethysts, _emeralds, _gold, _rubies, _silver);
        ResourceEvents.RaiseResourcesChanged(resources);
    }
}
