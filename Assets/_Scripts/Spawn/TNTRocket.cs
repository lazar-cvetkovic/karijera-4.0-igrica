using System.Collections;
using UnityEngine;

public sealed class TNTRocket : MonoBehaviour
{
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private ParticleSystem _explosion;

    [SerializeField] private float _flightDuration = 0.6f;
    [SerializeField] private float _curveHeight = 2f;
    [SerializeField] private float _maxLifetime = 5f;

    private Vector3 _startPoint;
    private Vector3 _targetPoint;
    private Vector3 _controlPoint;

    private float _time;
    private float _lifeTime;
    private float _explosionRadius;
    private float _damage;
    private LayerMask _blockLayer;

    private bool _initialized;
    private bool _isExploding;

    public void Initialize(Vector3 targetPoint, float explosionRadius, LayerMask blockLayer, float damage)
    {
        StopAllCoroutines();

        _meshRenderer.enabled = true;
        if (_explosion.isPlaying)
        {
            _explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        _time = 0f;
        _lifeTime = 0f;
        _isExploding = false;

        _startPoint = transform.position;
        _targetPoint = targetPoint;
        _explosionRadius = explosionRadius;
        _damage = damage;
        _blockLayer = blockLayer;

        float randomOffset = Random.Range(-1.5f, 1.5f);
        float randomHeight = Random.Range(_curveHeight * 0.5f, _curveHeight * 1.5f);

        Vector3 midPoint = (_startPoint + _targetPoint) * 0.5f;
        _controlPoint = midPoint + Vector3.up * randomHeight + transform.right * randomOffset;

        _initialized = true;
    }

    private void Update()
    {
        if (!_initialized)
            return;

        _time += Time.deltaTime;
        _lifeTime += Time.deltaTime;

        if (_lifeTime >= _maxLifetime)
        {
            ReleaseToPool();
            return;
        }

        float t = _time / _flightDuration;

        if (t >= 1f)
        {
            transform.position = _targetPoint;
            TryExplode();
            return;
        }

        Vector3 position = CalculateBezierPoint(t, _startPoint, _controlPoint, _targetPoint);
        transform.position = position;

        Vector3 direction = (_targetPoint - transform.position).normalized;
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
    }

    private void TryExplode()
    {
        if (_isExploding)
            return;

        _isExploding = true;

        Collider[] hits = Physics.OverlapSphere(transform.position, 0.1f, _blockLayer);

        if (hits.Length > 0)
        {
            TNTClicker.ExplodeBlocks(transform.position, _explosionRadius, _blockLayer, _damage, _targetPoint);
        }

        SpecialRocket special = GetComponent<SpecialRocket>();
        if (special != null)
        {
            special.OnImpact(transform.position, _explosionRadius, _blockLayer, _damage);
        }

        StartCoroutine(ExplosionRoutine());
    }

    private IEnumerator ExplosionRoutine()
    {
        _meshRenderer.enabled = false;

        _explosion.Play();

        yield return new WaitForSeconds(1.75f);

        ReleaseToPool();
    }

    private Vector3 CalculateBezierPoint(float t, Vector3 a, Vector3 b, Vector3 c)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & _blockLayer) != 0)
        {
            TryExplode();
        }
    }

    private void ReleaseToPool()
    {
        _initialized = false;
        GameObjectPool.Instance.Release(gameObject);
    }
}
