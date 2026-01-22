public class SilverBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddSilver(1);
    }
}