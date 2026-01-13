using UnityEngine;

public abstract class Block : MonoBehaviour
{
    public void Explode()
    {
        GiveResource();
        Destroy(gameObject);
    }

    protected abstract void GiveResource();
}