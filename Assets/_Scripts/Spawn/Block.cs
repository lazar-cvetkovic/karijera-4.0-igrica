using UnityEngine;

public sealed class Block : MonoBehaviour
{
    public void Explode(float radius, int maxBlocks)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);

        int destroyed = 0;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent<Block>(out Block block))
            {
                Destroy(block.gameObject);
                destroyed++;
            }
        }
    }
}



