using UnityEngine;

public abstract class SpecialRocket : MonoBehaviour
{
    public abstract void OnImpact(Vector3 position, float radius, LayerMask blockLayer, float damage);
}
