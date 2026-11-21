using UnityEngine.UI;
using DG.Tweening;
using UnityEngine;

public class ToastPopup : BasePanel
{
    [SerializeField] private RectTransform _card;

    private Sequence _sequence;

    public void SetContent(string title, string message)
    {
        GetControl<Text>("Title").text = title;
        GetControl<Text>("Message").text = message;
    }
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(false);

        //停止上一次动画，避免重复播放
        _sequence?.Kill();

        float visibleX = -32f;
        float hiddenX = _card.rect.width + 32f;

        //先把卡片放到屏幕右侧之外
        _card.anchoredPosition = new Vector2(hiddenX, -104f);

        _sequence = DOTween.Sequence();

        //即使游戏暂停，通知动画也继续播放
        _sequence.SetUpdate(true);

        //滑入
        _sequence.Append(
            _card.DOAnchorPosX(visibleX, 0.25f)
                .SetEase(Ease.OutCubic));

        //停留
        _sequence.AppendInterval(1.5f);

        //滑出
        _sequence.Append(
            _card.DOAnchorPosX(hiddenX, 0.25f)
                .SetEase(Ease.InCubic));

        //动画播放完毕，关闭弹窗
        _sequence.OnComplete(() =>
        {
            _sequence = null;
            UIMgr.Instance.HidePanel<ToastPopup>();
        });
    }
    
    private void OnDestroy()
    {
        _sequence?.Kill();
        _sequence = null;
    }
}
