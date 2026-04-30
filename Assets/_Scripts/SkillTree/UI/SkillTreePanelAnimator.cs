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

    [Header("Open")]
    [SerializeField] private float _backdropAlpha = 0.85f;
    [SerializeField] private float _openDuration = 0.35f;
    [SerializeField] private float _staggerDelay = 0.05f;

    [Header("Close")]
    [SerializeField] private float _closeDuration = 0.2f;

    private Vector3 _baseScale = Vector3.one;

    private void Awake()
    {
        if (_content != null) _baseScale = _content.localScale;
        if (_root != null) _root.alpha = 0f;
        if (_backdrop != null)
        {
            Color c = _backdrop.color; c.a = 0f; _backdrop.color = c;
        }
        gameObject.SetActive(false);
    }

    public void Open()
    {
        gameObject.SetActive(true);

        if (_root != null)
        {
            _root.alpha = 0f;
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
            _content.DOScale(_baseScale, _openDuration).SetEase(Ease.OutBack).SetTarget(_content);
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

    public void Close(System.Action onComplete)
    {
        if (_root != null)
        {
            _root.interactable = false;
            _root.blocksRaycasts = false;
        }

        Sequence seq = DOTween.Sequence().SetTarget(this);

        if (_content != null)
            seq.Join(_content.DOScale(_baseScale * 0.85f, _closeDuration).SetEase(Ease.InCubic));
        if (_root != null)
            seq.Join(_root.DOFade(0f, _closeDuration));
        if (_backdrop != null)
            seq.Join(_backdrop.DOFade(0f, _closeDuration));

        seq.OnComplete(() =>
        {
            gameObject.SetActive(false);
            onComplete?.Invoke();
        });
    }
}
