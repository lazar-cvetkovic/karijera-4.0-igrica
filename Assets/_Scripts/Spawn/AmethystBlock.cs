public class AmethystBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddAmethysts(1);
    }
}
