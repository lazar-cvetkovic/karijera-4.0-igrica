using DG.Tweening;
using TMPro;
using UnityEngine;

public class CounterTextAnimation : MonoBehaviour
{
    [Header("Animation Colors")]
    [SerializeField] Color _increaseColor = Color.green;
    [SerializeField] Color _decreaseColor = Color.red;

    [Header("Animation Settings")]
    [SerializeField] float _valueTweenDuration = 0.5f;
    [SerializeField] float _colorFlashDuration = 0.2f;
    [SerializeField] float _punchScaleIntensity = 0.2f;
    [SerializeField] int _punchVibrato = 10;
    [SerializeField] float _punchElasticity = 1f;

    [Header("Text Settings")]
    [SerializeField] string _prefix = string.Empty;
    [SerializeField] string _sufix = string.Empty;

    private TextMeshProUGUI _counterText;
    private Color _defaultColor;
    private Vector3 _defaultScale;
    private float _currentValue = 0;

    private Tween _valueTween;
    private Tween _colorTween;
    private Tween _scaleTween;

    private void Awake()
    {
        _counterText = GetComponent<TextMeshProUGUI>();

        if (_counterText == null)
        {
            Debug.LogError("CounterTextAnimation: No TextMeshProUGUI component found!");
            return;
        }

        _defaultColor = _counterText.color;
        _defaultScale = _counterText.transform.localScale;
    }

    public void SetValueAndAnimateInt(int newValue) => SetValueAndAnimateFloat(newValue);

    public void SetValueAndAnimateFloat(float newValue)
    {
        if (_counterText == null || newValue == _currentValue) return;

        _valueTween?.Kill();
        _colorTween?.Kill();
        _scaleTween?.Kill();

        _counterText.transform.localScale = _defaultScale;

        Color targetColor = _defaultColor;
        if (newValue > _currentValue)
        {
            targetColor = _increaseColor;
        }
        else if (newValue < _currentValue)
        {
            targetColor = _decreaseColor;
        }

        float tempValue = _currentValue;
        _valueTween = DOTween.To(() => tempValue, x =>
            {
                tempValue = x;
                int displayValue = Mathf.RoundToInt(tempValue);
                _counterText.text = $"{_prefix}{displayValue:N0}{_sufix}";

            }, newValue, _valueTweenDuration)
            .SetEase(Ease.OutCubic)
            .OnUpdate(() => _currentValue = Mathf.RoundToInt(tempValue))
            .OnComplete(() => _currentValue = newValue);

        _colorTween = _counterText.DOColor(targetColor, _colorFlashDuration)
            .OnComplete(() => _counterText.DOColor(_defaultColor, _colorFlashDuration));

        _scaleTween = _counterText.transform
            .DOPunchScale(Vector3.one * _punchScaleIntensity, _valueTweenDuration, _punchVibrato, _punchElasticity)
            .OnComplete(() => _counterText.transform.localScale = _defaultScale);
    }

    public void SetValue(float newValue)
    {
        if (_counterText == null) return;
        _counterText.text = newValue.ToString("N0");
    }

    public void SetValue(string newValue)
    {
        if (_counterText == null) return;
        _counterText.text = newValue;
    }
}