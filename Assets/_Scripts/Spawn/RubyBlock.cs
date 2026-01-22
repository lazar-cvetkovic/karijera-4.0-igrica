public class RubyBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddRubies(1);
    }
}
