using DG.Tweening;
using UnityEngine;

public class DOTweenMgr : BaseMgr<DOTweenMgr>
{
    private DOTweenMgr() { }

    /// <summary>
    /// 滑入 → 停留 → 滑出。
    /// 调用方保存返回值，负责提前停止动画
    /// </summary>
    public Sequence SlideInAndOut(
        RectTransform target,
        Vector2 hiddenPosition,
        Vector2 visiblePosition,
        float moveDuration = 0.25f,
        float stayDuration = 1.5f)
    {
        target.anchoredPosition = hiddenPosition;

        var sequence = DOTween.Sequence();
        
        sequence.SetUpdate(true);
        
        sequence.SetLink(target.gameObject);
        
        sequence.Append(
            target.DOAnchorPos(visiblePosition, moveDuration)
                .SetEase(Ease.OutCubic));
        
        sequence.AppendInterval(stayDuration);
        
        sequence.Append(
            target.DOAnchorPos(hiddenPosition, moveDuration)
                .SetEase(Ease.InCubic));
        
        return sequence;
    }
    
    
    /// <summary>
    /// 弹窗淡入，同时内容从 90% 放大到正常大小。
    /// </summary>
    public Sequence PopupIn(
        RectTransform panel,
        CanvasGroup canvasGroup,
        float duration = 0.2f)
    {
        //设置动画初始状态
        panel.localScale = Vector3.one * 0.9f;
        canvasGroup.alpha = 0f;

        var sequence = DOTween.Sequence();

        sequence.SetUpdate(true);
        sequence.SetLink(canvasGroup.gameObject);

        //整个弹窗淡入，包含遮罩
        sequence.Append(
            canvasGroup.DOFade(1f, duration)
                .SetEase(Ease.OutCubic));

        //内容同时放大，遮罩不参与缩放
        sequence.Join(
            panel.DOScale(Vector3.one, duration)
                .SetEase(Ease.OutCubic));

        return sequence;
    }
    
    /// <summary>
    /// 弹窗淡出，同时内容缩小。
    /// </summary>
    public Sequence PopupOut(
        RectTransform panel,
        CanvasGroup canvasGroup,
        float duration = 0.15f)
    {
        var sequence = DOTween.Sequence();

        sequence.SetUpdate(true);
        sequence.SetLink(canvasGroup.gameObject);

        sequence.Append(
            canvasGroup.DOFade(0f, duration)
                .SetEase(Ease.InCubic));

        sequence.Join(
            panel.DOScale(Vector3.one * 0.95f, duration)
                .SetEase(Ease.InCubic));

        return sequence;
    }
    
    public Tween ScaleTo(
        RectTransform target,
        Vector3 scale,
        float duration)
    {
        return target.DOScale(scale, duration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .SetLink(target.gameObject);
    }
}