using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SkillTreeConnectionRenderer : MonoBehaviour
{
    [SerializeField] private float _thickness = 6f;

    private RectTransform _from;
    private RectTransform _to;
    private RectTransform _rectTransform;
    private Image _image;
    private SkillTreeConnectionAnimator _animator;

    public RectTransform From => _from;
    public RectTransform To => _to;
    public Image Image => _image;
    public RectTransform Rect => _rectTransform;

    public void SetEndpoints(RectTransform from, RectTransform to)
    {
        _from = from;
        _to = to;
        EnsureCached();
        Refresh();
    }

    private void Awake()
    {
        EnsureCached();
    }

    private void OnEnable()
    {
        EnsureCached();
        Refresh();
    }

    private void EnsureCached()
    {
        if (_rectTransform == null) _rectTransform = (RectTransform)transform;
        if (_image == null) _image = GetComponent<Image>();
        if (_animator == null) _animator = GetComponent<SkillTreeConnectionAnimator>();

        // Anchor to parent center; pivot left-center so we extend rightward.
        _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        _rectTransform.pivot = new Vector2(0f, 0.5f);
    }

    private void LateUpdate()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (_from == null || _to == null) return;
        if (_rectTransform == null || _image == null) return;

        bool active = _from.gameObject.activeInHierarchy && _to.gameObject.activeInHierarchy;
        if (_image.enabled != active) _image.enabled = active;
        if (!active) return;

        RectTransform parent = _rectTransform.parent as RectTransform;
        if (parent == null) return;

        // Convert both endpoints into the renderer's parent-local space via world space.
        // This is correct under any canvas render mode and any anchor configuration.
        Vector3 fromWorld = _from.position;
        Vector3 toWorld = _to.position;
        Vector3 fromLocal3 = parent.InverseTransformPoint(fromWorld);
        Vector3 toLocal3 = parent.InverseTransformPoint(toWorld);
        Vector2 fromLocal = new Vector2(fromLocal3.x, fromLocal3.y);
        Vector2 toLocal = new Vector2(toLocal3.x, toLocal3.y);

        Vector2 dir = toLocal - fromLocal;
        float distance = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        _rectTransform.anchoredPosition = fromLocal;
        _rectTransform.sizeDelta = new Vector2(distance, _thickness);
        _rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
