public class SilverBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Silver;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddSilver(1);
    }
}
