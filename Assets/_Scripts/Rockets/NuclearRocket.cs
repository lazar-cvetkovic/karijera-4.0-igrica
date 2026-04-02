using UnityEngine;

public class NuclearRocket : SpecialRocket
{
    [SerializeField] private float _nuclearRadius = 5f;

    public override void OnImpact(Vector3 position, float radius, LayerMask blockLayer, float damage)
    {
        TNTClicker.ExplodeBlocks(position, _nuclearRadius, blockLayer, damage);
    }
}
