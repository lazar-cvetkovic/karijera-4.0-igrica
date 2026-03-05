using UnityEngine;

public sealed class CameraController : Singleton<CameraController>
{
    [Header("Orbit Settings")]
    [SerializeField] private Transform _orbitCenterOverride;
    [SerializeField] private float _rotationSpeed = 180f;
    [SerializeField] private float _zoomSpeed = 12f;
    [SerializeField] private float _minZoom = 6f;
    [SerializeField] private float _maxZoom = 30f;
    [SerializeField] private float _minPitch = 15f;
    [SerializeField] private float _maxPitch = 80f;
    [SerializeField] private bool _requireRightMouseForRotation = true;

    [Header("Shake Settings")]
    [SerializeField] private float _defaultDuration = 0.3f;
    [SerializeField] private float _defaultAmplitude = 0.5f;
    [SerializeField] private float _defaultFrequency = 25f;
    [SerializeField] private bool _useUnscaledTime = false;

    private float _yaw;
    private float _pitch;
    private float _distance;

    private float _shakeTimeRemaining;
    private float _shakeDuration;
    private float _shakeAmplitude;
    private float _shakeFrequency;

    private float _noiseSeedX;
    private float _noiseSeedY;

    protected override void Awake()
    {
        base.Awake();

        _noiseSeedX = UnityEngine.Random.Range(0f, 100f);
        _noiseSeedY = UnityEngine.Random.Range(0f, 100f);

        InitializeOrbitFromCurrentTransform();
    }

    private void LateUpdate()
    {
        HandleOrbitInput();
        UpdateOrbitAndLookAt();
    }

    private void InitializeOrbitFromCurrentTransform()
    {
        Vector3 center = GetOrbitCenter();
        Vector3 offset = transform.position - center;
        _distance = Mathf.Clamp(offset.magnitude, _minZoom, _maxZoom);

        if (_distance <= 0.0001f)
        {
            _distance = Mathf.Clamp((_minZoom + _maxZoom) * 0.5f, _minZoom, _maxZoom);
            offset = new Vector3(0f, _distance * 0.5f, -_distance);
        }

        Vector3 dir = offset.normalized;
        _yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        _pitch = Mathf.Asin(dir.y) * Mathf.Rad2Deg;
        _pitch = Mathf.Clamp(_pitch, _minPitch, _maxPitch);
    }

    private void HandleOrbitInput()
    {
        bool canRotate = !_requireRightMouseForRotation || Input.GetMouseButton(1);
        if (canRotate)
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");

            _yaw += mouseX * _rotationSpeed * Time.deltaTime;
            _pitch -= mouseY * _rotationSpeed * Time.deltaTime;
            _pitch = Mathf.Clamp(_pitch, _minPitch, _maxPitch);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (!Mathf.Approximately(scroll, 0f))
        {
            _distance -= scroll * _zoomSpeed;
            _distance = Mathf.Clamp(_distance, _minZoom, _maxZoom);
        }
    }

    private void UpdateOrbitAndLookAt()
    {
        Vector3 center = GetOrbitCenter();
        Quaternion orbitRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 baseOffset = orbitRotation * (Vector3.back * _distance);
        Vector3 shakeOffset = CalculateShakeOffset();

        transform.position = center + baseOffset + shakeOffset;
        transform.LookAt(center);
    }

    private Vector3 GetOrbitCenter()
    {
        if (_orbitCenterOverride != null)
        {
            return _orbitCenterOverride.position;
        }

        return BlockSpawner.MapCenter;
    }

    private Vector3 CalculateShakeOffset()
    {
        if (_shakeTimeRemaining <= 0f)
        {
            return Vector3.zero;
        }

        float deltaTime = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _shakeTimeRemaining -= deltaTime;

        if (_shakeTimeRemaining <= 0f)
        {
            return Vector3.zero;
        }

        float progress = 1f - (_shakeTimeRemaining / _shakeDuration);
        float damping = 1f - progress;

        float time = (_useUnscaledTime ? Time.unscaledTime : Time.time) * _shakeFrequency;

        float offsetX = (Mathf.PerlinNoise(_noiseSeedX, time) - 0.5f) * 2f;
        float offsetY = (Mathf.PerlinNoise(_noiseSeedY, time) - 0.5f) * 2f;

        Vector3 offset = new Vector3(offsetX, offsetY, 0f) * (_shakeAmplitude * damping);
        return transform.right * offset.x + transform.up * offset.y;
    }

    public void ShakeCamera()
    {
        ShakeCamera(_defaultDuration, _defaultAmplitude, _defaultFrequency);
    }

    public void ShakeCamera(float duration, float amplitude, float frequency)
    {
        if (duration <= 0f || amplitude <= 0f)
            return;

        _shakeDuration = duration;
        _shakeTimeRemaining = duration;
        _shakeAmplitude = amplitude;
        _shakeFrequency = frequency;
    }
}
