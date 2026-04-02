using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SkillTreeConnectionRenderer : MonoBehaviour
{
    private RectTransform _from;
    private RectTransform _to;
    private RectTransform _rectTransform;
    private Image _image;

    public void SetEndpoints(RectTransform from, RectTransform to)
    {
        _from = from;
        _to = to;
        _rectTransform = (RectTransform)transform;
        _image = GetComponent<Image>();
        _rectTransform.pivot = new Vector2(0f, 0.5f);
        
        TryInitializeRectPosition();
    }

    private void OnEnable()
    {
        TryInitializeRectPosition();
    }

    private void TryInitializeRectPosition()
    {
        if (_from == null || _to == null)
            return;

        bool fromActive = _from.gameObject.activeInHierarchy;
        bool toActive = _to.gameObject.activeInHierarchy;

        if (_image != null)
        {
            _image.enabled = fromActive && toActive;
        }

        if (!fromActive || !toActive)
            return;

        Vector2 fromPos = _from.anchoredPosition;
        Vector2 toPos = _to.anchoredPosition;
        Vector2 direction = toPos - fromPos;
        float distance = direction.magnitude;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        _rectTransform.anchoredPosition = fromPos;
        _rectTransform.sizeDelta = new Vector2(distance, _rectTransform.sizeDelta.y);
        _rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
