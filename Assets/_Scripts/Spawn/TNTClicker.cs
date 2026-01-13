
using UnityEngine;

public sealed class TNTClicker : MonoBehaviour
{
    [SerializeField] private float _explosionRadius = 2.5f;
    [SerializeField] private int _maxDestroyedBlocks = 12;
    [SerializeField] private LayerMask _blockLayer;

    private Camera _camera;

    private void Awake()
    {
        _camera = Camera.main;
    }

    private void Update()
    {
        bool isLeftMouseClicked = Input.GetMouseButtonDown(0);
        if (isLeftMouseClicked)
        {
            ExplodeTheBlockThatHasBeenHit();
        }
    }

    private void ExplodeTheBlockThatHasBeenHit()
    {
        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, _blockLayer))
        {
            if (hit.collider.TryGetComponent(out Block block))
            {
                ExplodeBlocksInSphere(block);
            }
        }
    }

    private void ExplodeBlocksInSphere(Block block)
    {
        ExplodeNeighbourBlocks(block);
        block.Explode();
    }

    private void ExplodeNeighbourBlocks(Block block)
    {
        Collider[] hits = Physics.OverlapSphere(block.transform.position, _explosionRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].TryGetComponent(out Block neighbourBlock))
            {
                neighbourBlock.Explode();
            }
        }
    }
}