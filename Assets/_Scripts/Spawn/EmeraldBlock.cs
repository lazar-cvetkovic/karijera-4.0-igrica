public class EmeraldBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Emerald;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddEmeralds(1);
    }
}
