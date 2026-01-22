using System;

public class ResourceEvents
{
    public static event Action<ResourcesData> ResourcesChanged;

    public static void RaiseResourcesChanged(ResourcesData resources)
    {
        ResourcesChanged?.Invoke(resources);
    }
}
