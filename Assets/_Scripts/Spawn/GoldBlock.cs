public class GoldBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Gold;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddGold(1);
    }
}
