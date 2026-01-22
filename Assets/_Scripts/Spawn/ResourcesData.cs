public class ResourcesData
{
    public int Diamonds { get; private set; }
    public int Amethyst { get; private set; }
    public int Emerald { get; private set; }
    public int Gold { get; private set; }
    public int Ruby { get; private set; }
    public int Silver { get; private set; }

    public ResourcesData(int diamonds, int amethyst, int emerald, int gold, int ruby, int silver)
    {
        Diamonds = diamonds;
        Amethyst = amethyst;
        Emerald = emerald;
        Gold = gold;
        Ruby = ruby;
        Silver = silver;
    }
}