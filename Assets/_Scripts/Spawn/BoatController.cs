using UnityEngine;

public sealed class BoatController : MonoBehaviour
{
    private Vector3 _orbitCenter;
    private float _orbitRadius;
    private float _orbitSpeed;
    private float _bobAmplitude;
    private float _bobFrequency;
    private float _angle;
    private float _baseY;

    public void Initialize(Vector3 orbitCenter, float orbitRadius, float orbitSpeed,
        float bobAmplitude, float bobFrequency, float startAngle)
    {
        _orbitCenter = orbitCenter;
        _orbitRadius = orbitRadius;
        _orbitSpeed = orbitSpeed;
        _bobAmplitude = bobAmplitude;
        _bobFrequency = bobFrequency;
        _angle = startAngle;
        _baseY = orbitCenter.y;
    }

    private void Update()
    {
        _angle += _orbitSpeed * Time.deltaTime;

        float x = _orbitCenter.x + Mathf.Cos(_angle) * _orbitRadius;
        float z = _orbitCenter.z + Mathf.Sin(_angle) * _orbitRadius;
        float y = _baseY + Mathf.Sin(Time.time * _bobFrequency + _angle) * _bobAmplitude;

        Vector3 nextPos = new Vector3(x, y, z);

        // Face movement direction
        Vector3 forward = nextPos - transform.position;
        if (forward.sqrMagnitude > 0.0001f)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), Time.deltaTime * 2f);
        }

        transform.position = nextPos;

        // Slight roll from bobbing for realism
        float roll = Mathf.Cos(Time.time * _bobFrequency + _angle) * _bobAmplitude * 8f;
        Vector3 euler = transform.eulerAngles;
        euler.z = roll;
        transform.eulerAngles = euler;
    }
}
