public class DiamondBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Diamond;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddDiamonds(1);
    }
}
