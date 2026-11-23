using DG.Tweening;
using UnityEngine;

public abstract class TweenPanel : BasePanel
{
    [SerializeField] protected RectTransform _panel;

    protected Sequence _sequence;

    protected void StopAnimation()
    {
        _sequence?.Kill(false);
        _sequence = null;
    }

    protected virtual void OnDisable()
    {
        StopAnimation();
    }

    protected virtual void OnDestroy()
    {
        StopAnimation();
    }
}