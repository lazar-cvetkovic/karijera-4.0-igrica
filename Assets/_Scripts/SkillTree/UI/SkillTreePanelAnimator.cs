using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreePanelAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup _root;
    [SerializeField] private Image _backdrop;
    [SerializeField] private RectTransform _content;
    [SerializeField] private Transform[] _staggerTargets;
    [SerializeField] private RectTransform _ambientBackdrop;

    [Header("Open")]
    [SerializeField] private float _backdropAlpha = 0.85f;
    [SerializeField] private float _openDuration = 0.35f;
    [SerializeField] private float _staggerDelay = 0.05f;

    [Header("Close")]
    [SerializeField] private float _closeDuration = 0.2f;
    [SerializeField] private float _exhalePunch = 0.05f;
    [SerializeField] private float _exhaleDuration = 0.15f;

    [Header("Ambient")]
    [SerializeField] private float _ambientRotateSeconds = 90f;

    private Vector3 _baseScale = Vector3.one;
    private bool _initialized;
    private bool _cameraDisabledByPanel;

    public event Action Opened;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        if (_content != null) _baseScale = _content.localScale;

        // Soft-hide via CanvasGroup so all descendant Awakes still run (tooltip, connections, nodes).
        if (_root != null)
        {
            _root.alpha = 0f;
            _root.interactable = false;
            _root.blocksRaycasts = false;
        }
        if (_backdrop != null)
        {
            Color c = _backdrop.color; c.a = 0f; _backdrop.color = c;
        }

        if (_ambientBackdrop != null)
        {
            _ambientBackdrop.DOLocalRotate(new Vector3(0f, 0f, 360f), _ambientRotateSeconds, RotateMode.FastBeyond360)
                .SetLoops(-1, LoopType.Restart)
                .SetEase(Ease.Linear)
                .SetTarget(_ambientBackdrop);
        }
    }

    public void Open()
    {
        EnsureInitialized();
        // TODO: SFX panel_open

        // Pause game camera input so mouse drag/scroll inside the panel doesn't also orbit the world.
        if (CameraController.Instance != null && CameraController.Instance.enabled)
        {
            CameraController.Instance.enabled = false;
            _cameraDisabledByPanel = true;
        }

        if (_root != null)
        {
            DOTween.Kill(_root);
            _root.interactable = true;
            _root.blocksRaycasts = true;
            _root.DOFade(1f, _openDuration * 0.6f).SetTarget(_root);
        }

        if (_backdrop != null)
        {
            DOTween.Kill(_backdrop);
            _backdrop.DOFade(_backdropAlpha, _openDuration * 0.7f).SetTarget(_backdrop);
        }

        if (_content != null)
        {
            DOTween.Kill(_content);
            _content.localScale = _baseScale * 0.85f;
            _content.DOScale(_baseScale, _openDuration)
                .SetEase(Ease.OutBack)
                .SetTarget(_content)
                .OnComplete(() => Opened?.Invoke());
        }
        else
        {
            Opened?.Invoke();
        }

        if (_staggerTargets != null)
        {
            for (int i = 0; i < _staggerTargets.Length; i++)
            {
                Transform t = _staggerTargets[i];
                if (t == null) continue;
                DOTween.Kill(t);
                t.localScale = Vector3.one * 0.7f;
                CanvasGroup cg = t.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 0f;
                Sequence seq = DOTween.Sequence().SetTarget(t);
                seq.AppendInterval(i * _staggerDelay);
                seq.Append(t.DOScale(1f, _openDuration * 0.7f).SetEase(Ease.OutBack));
                if (cg != null) seq.Join(cg.DOFade(1f, _openDuration * 0.7f));
            }
        }
    }

    public void Close(Action onComplete)
    {
        // TODO: SFX panel_close

        if (_root != null)
        {
            _root.interactable = false;
            _root.blocksRaycasts = false;
        }

        DOTween.Kill(this);
        Sequence seq = DOTween.Sequence().SetTarget(this);

        if (_content != null)
        {
            DOTween.Kill(_content);
            seq.Append(_content.DOPunchScale(Vector3.one * _exhalePunch, _exhaleDuration, 6, 0.6f));
            seq.Append(_content.DOScale(_baseScale * 0.85f, _closeDuration).SetEase(Ease.InCubic));
        }
        if (_root != null)
            seq.Join(_root.DOFade(0f, _closeDuration));
        if (_backdrop != null)
            seq.Join(_backdrop.DOFade(0f, _closeDuration));

        seq.OnComplete(() =>
        {
            // Only re-enable the camera if WE were the ones who disabled it (something else might have killed it independently).
            if (_cameraDisabledByPanel && CameraController.Instance != null)
            {
                CameraController.Instance.enabled = true;
                _cameraDisabledByPanel = false;
            }
            onComplete?.Invoke();
        });
    }
}
