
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
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, _blockLayer))
        {
            if (hit.collider.TryGetComponent<Block>(out Block block))
            {
                block.Explode(_explosionRadius, _maxDestroyedBlocks);
            }
        }
    }
}