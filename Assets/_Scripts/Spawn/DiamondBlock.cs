public class DiamondBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddDiamond(1);
    }
}
