public class DiamondBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddDiamonds(1);
    }
}
