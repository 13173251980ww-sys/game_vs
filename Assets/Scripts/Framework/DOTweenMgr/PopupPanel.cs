using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

public abstract class PopupPanel : TweenPanel
{
    private bool _isClosing;

    public override void ShowMe()
    {
        _isClosing = false;
        StopAnimation();
        
        base.ShowMe();
        
        MusicMgr.Instance.PlaySound("open_001");

        _sequence = DOTweenMgr.Instance.PopupIn(
            _panel,
            GetComponent<CanvasGroup>());
    }

    public override void HideMe(UnityAction callback = null)
    {
        if (_isClosing)
            return;

        _isClosing = true;
        StopAnimation();

        var canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        
        MusicMgr.Instance.PlaySound("close_001");

        _sequence = DOTweenMgr.Instance.PopupOut(
            _panel,
            canvasGroup);

        _sequence.OnComplete(() =>
        {
            _sequence = null;
            _isClosing = false;
            
            base.HideMe(callback);
        });
    }
}