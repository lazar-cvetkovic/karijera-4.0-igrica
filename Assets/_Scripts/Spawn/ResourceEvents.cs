using System;

public class ResourceEvents
{
    public static event Action<int> DiamondsChanged;

    public static void RaiseDiamondsChanged(int diamonds)
    {
        DiamondsChanged?.Invoke(diamonds);
    }
}