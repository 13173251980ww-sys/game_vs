using UnityEngine.UI;

public class ChangePasswordPopup : PopupPanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CancelButton":
                UIMgr.Instance.HidePanel<ChangePasswordPopup>();
                break;
            case "ConfirmButton":
                SubmitChangePassword();
                break;
            case "Backdrop":
                UIMgr.Instance.HidePanel<ChangePasswordPopup>();
                break;
        }
    }
    
    private void SubmitChangePassword()
    {
        string oldPassword =
            GetControl<InputField>("OldPasswordInput").text;

        string newPassword =
            GetControl<InputField>("NewPasswordInput").text;

        string confirmPassword =
            GetControl<InputField>("ConfirmPasswordInput").text;

        if (string.IsNullOrEmpty(oldPassword))
        {
            ShowTip("请输入旧密码");
            return;
        }

        if (string.IsNullOrEmpty(newPassword) ||
            newPassword.Length < 15 ||
            newPassword.Length > 20)
        {
            ShowTip("新密码长度必须在 15 到 20 个字符之间");
            return;
        }

        if (newPassword != confirmPassword)
        {
            ShowTip("两次输入的新密码不一致");
            return;
        }

        if (oldPassword == newPassword)
        {
            ShowTip("新密码不能与旧密码相同");
            return;
        }

        var request = new ChangePasswordRequest
        {
            oldPassword = oldPassword,
            newPassword = newPassword
        };

        NetWorkMgr._httpAPI.Post<ChangePasswordResponse>(
            "/api/auth/change-password",
            request,
            OnChangePasswordSucceeded);
    }
    
    private void OnChangePasswordSucceeded(
        ChangePasswordResponse response)
    {
        if (this == null)
            return;

        if (response == null || !response.changed)
        {
            ShowTip("未收到有效的修改结果");
            return;
        }

        UIMgr.Instance.HidePanel<ChangePasswordPopup>();

        ShowTip("密码修改成功，下次登录请使用新密码");
    }
    
    private void ShowTip(string message)
    {
        UIMgr.Instance.ShowPanel<TipPopup>(
            E_UILayer.System,
            panel => panel.SetMessage(message));
    }
}