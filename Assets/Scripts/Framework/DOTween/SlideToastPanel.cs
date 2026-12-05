using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

public abstract class SlideToastPanel : TweenPanel
{
    public override void ShowMe()
    {
        StopAnimation();
        base.ShowMe();

        var visiblePosition = new Vector2(-32f, -104f);
        var hiddenPosition = new Vector2(
            _panel.rect.width + 32f, -104f);

        _sequence = DOTweenMgr.Instance.SlideInAndOut(
            _panel,
            hiddenPosition,
            visiblePosition);

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            CloseSelf();
        });
    }

    public override void HideMe(UnityAction callback = null)
    {
        StopAnimation();
        base.HideMe(callback);
    }
    
    protected abstract void CloseSelf();
}