public class AmethystBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Amethyst;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddAmethysts(1);
    }
}
