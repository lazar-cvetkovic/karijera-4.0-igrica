using UnityEngine;

public class ResourceManager : SingletonPersistent<ResourceManager>
{
    private int _diamonds = 0;

    public void AddDiamond(int amount)
    {
        _diamonds += amount;
        ResourceEvents.RaiseDiamondsChanged(_diamonds);

        Debug.Log($"Total Diamonds: {_diamonds}");
    }

    public int GetDiamonds() => _diamonds;
}
