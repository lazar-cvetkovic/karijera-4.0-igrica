using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class PostProcessingController : Singleton<PostProcessingController>
{
    [Header("Chromatic Aberration Settings")]
    [SerializeField] private Volume _volume;
    [SerializeField] private float _defaultDuration = 0.4f;
    [SerializeField] private float _peakIntensity = 0.8f;

    private ChromaticAberration _chromatic;
    private Tween _activeTween;

    protected override void Awake()
    {
        base.Awake();

        if (_volume.profile.TryGet(out _chromatic))
        {
            _chromatic.intensity.Override(0f);
        }
        else
        {
            Debug.LogError("Chromatic Aberration not found in Volume!");
        }
    }

    public void PlayExplosionEffect()
    {
        if (_chromatic == null)
            return;

        _activeTween?.Kill();

        _chromatic.intensity.Override(0f);

        _activeTween = DOTween.To(
                () => _chromatic.intensity.value,
                value => _chromatic.intensity.Override(value),
                _peakIntensity, 
                _defaultDuration * 0.3f
            )
            .SetEase(Ease.OutExpo)
            .OnComplete(() =>
            {
                DOTween.To(
                        () => _chromatic.intensity.value,
                        value => _chromatic.intensity.Override(value),
                        0f,
                        _defaultDuration * 0.7f
                    )
                    .SetEase(Ease.InQuad);
            });
    }
}