public class RubyBlock : Block
{
    public override ResourceType ResourceType => ResourceType.Ruby;

    protected override void GiveResource()
    {
        ResourceManager.Instance.AddRubies(1);
    }
}
