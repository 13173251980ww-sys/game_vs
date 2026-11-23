using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonTween : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerExitHandler
{
    [SerializeField] private RectTransform _target;

    private Button _button;
    private Tween _tween;
    private Vector3 _originalScale;

    private bool _isPressed;
    private int _pointerId;

    private void Awake()
    {
        _button = GetComponent<Button>();

        if (_target == null)
            _target = GetComponent<RectTransform>();

        _originalScale = _target.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !_button.IsActive() ||
            !_button.IsInteractable() ||
            _isPressed)
        {
            return;
        }

        _isPressed = true;
        _pointerId = eventData.pointerId;
        
        MusicMgr.Instance.PlaySound("click_001");

        PlayScale(_originalScale * 0.96f, 0.08f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        RestoreScale(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreScale(eventData);
    }

    private void RestoreScale(PointerEventData eventData)
    {
        if (!_isPressed || eventData.pointerId != _pointerId)
            return;

        _isPressed = false;
        PlayScale(_originalScale, 0.1f);
    }

    private void PlayScale(Vector3 scale, float duration)
    {
        StopAnimation();

        _tween = DOTweenMgr.Instance.ScaleTo(
            _target, scale, duration);
    }

    private void StopAnimation()
    {
        _tween?.Kill(false);
        _tween = null;
    }

    private void OnDisable()
    {
        StopAnimation();
        _isPressed = false;

        if (_target != null)
            _target.localScale = _originalScale;
    }

    private void OnDestroy()
    {
        StopAnimation();
    }
}