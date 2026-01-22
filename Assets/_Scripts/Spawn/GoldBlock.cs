public class GoldBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddGold(1);
    }
}
