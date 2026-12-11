using System;
using UnityEngine.UI;

/// <summary>
/// 展示当前对局的结算界面。
/// </summary>
public class BattleResultPopup : PopupPanel
{
    private Action _onButtonClick;

    public void SetResult(string result, Action onButtonClick, string buttonLabel = "返回房间")
    {
        GetControl<Text>("ResultValue").text = result;
        GetControl<Button>("ReturnToRoomButton").GetComponentInChildren<Text>().text = buttonLabel;
        _onButtonClick = onButtonClick;
        SetReturnInteractable(onButtonClick != null);
    }

    public void SetReturnInteractable(bool interactable)
    {
        GetControl<Button>("ReturnToRoomButton").interactable = interactable;
    }

    protected override void ClickButton(string controlName)
    {
        if (controlName != "ReturnToRoomButton")
            return;

        var button = GetControl<Button>("ReturnToRoomButton");
        if (!button.interactable)
            return;

        button.interactable = false;
        _onButtonClick?.Invoke();
    }
}
