public class EmeraldBlock : Block
{
    protected override void GiveResource()
    {
        ResourceManager.Instance.AddEmeralds(1);
    }
}
