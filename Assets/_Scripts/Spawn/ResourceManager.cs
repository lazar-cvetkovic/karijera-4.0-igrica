using UnityEngine;

public class ResourceManager : SingletonPersistent<ResourceManager>
{
    private int _diamonds = 0;
    private int _amethysts = 0;
    private int _emeralds = 0;
    private int _gold = 0;
    private int _rubies = 0;
    private int _silver = 0;

    public void AddDiamonds(int amount)
    {
        _diamonds += amount;
        CallResourcesChangedEvent();

        Debug.Log($"Total Diamonds: {_diamonds}");
    }

    public void AddAmethysts(int amount)
    {
        _amethysts += amount;
        CallResourcesChangedEvent();
        Debug.Log($"Total Amethysts: {_amethysts}");
    }

    public void AddEmeralds(int amount)
    {
        _emeralds += amount;
        CallResourcesChangedEvent();
        Debug.Log($"Total Emeralds: {_emeralds}");
    }

    public void AddGold(int amount)
    {
        _gold += amount;
        CallResourcesChangedEvent();
        Debug.Log($"Total Gold: {_gold}");
    }

    public void AddRubies(int amount)
    {
        _rubies += amount;
        CallResourcesChangedEvent();
        Debug.Log($"Total Rubies: {_rubies}");
    }

    public void AddSilver(int amount)
    {
        _silver += amount;
        CallResourcesChangedEvent();
        Debug.Log($"Total Silver: {_silver}");
    }

    private void CallResourcesChangedEvent()
    {
        var resources = new ResourcesData(_diamonds, _amethysts, _emeralds, _gold, _rubies, _silver);
        ResourceEvents.RaiseResourcesChanged(resources);
    }
}
