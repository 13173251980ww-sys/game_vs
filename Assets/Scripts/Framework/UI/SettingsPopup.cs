using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsPopup : PopupPanel
{
    private const string DamageNumbersKey = "ShowDamageNumbers";
    public static bool ShowDamageNumbers => PlayerPrefs.GetInt(DamageNumbersKey, 1) != 0;

    protected override void ToggleValueChanged(string controlName, bool value)
    {
        if (controlName != "DamageNumbersToggle") return;
        PlayerPrefs.SetInt(DamageNumbersKey, value ? 1 : 0);
        PlayerPrefs.Save();
        if (!value)
            UIMgr.Instance.GetPanel<BattlePanel>()?.ClearDamageNumbers();
    }

    private bool CanManageAccount =>
        SceneManager.GetActiveScene().name != "LoginScene" &&
        !string.IsNullOrEmpty(AuthSession.AccessToken);
    
    protected override void ClickButton(string controlName)
    {
        if ((controlName == "ChangePasswordButton" ||
             controlName == "LogoutButton") &&
            !CanManageAccount)
        {
            return;
        }
        
        switch (controlName)
        {
            case "CloseButton":
                PlayerPrefs.Save();
                UIMgr.Instance.HidePanel<SettingsPopup>();
                break;
            case "LogoutButton":
                UIMgr.Instance.ShowPanel<LogoutConfirmPopup>(E_UILayer.System);
                break;
            case "ChangePasswordButton":
                UIMgr.Instance.ShowPanel<ChangePasswordPopup>(
                    E_UILayer.Top);
                break;
            case "Backdrop":
                UIMgr.Instance.HidePanel<SettingsPopup>();
                break;
            
        }
    }
    
    public override void ShowMe()
    {
        base.ShowMe();
        GetControl<Toggle>("DamageNumbersToggle").SetIsOnWithoutNotify(ShowDamageNumbers);
        
        bool showAccount = CanManageAccount;

        string[] accountObjects =
        {
            "AccountSection",
            "AccountSectionTitle",
            "AccountLabel",
            "AccountName",
            "ChangePasswordButton",
            "LogoutButton"
        };

        foreach (string objectName in accountObjects)
        {
            transform.Find($"Panel/{objectName}")
                .gameObject.SetActive(showAccount);
        }

        float musicValue = MusicMgr.Instance.BKMusicValue;
        float soundValue = MusicMgr.Instance.SoundValue;
        
        GetControl<Text>("AccountName").text =
            showAccount ? AuthSession.Username : "";

        GetControl<Slider>("MusicSlider")
            .SetValueWithoutNotify(musicValue);

        GetControl<Slider>("EffectsSlider")
            .SetValueWithoutNotify(soundValue);

        GetControl<Text>("MusicValue").text =
            $"{Mathf.RoundToInt(musicValue * 100)}%";

        GetControl<Text>("EffectsValue").text =
            $"{Mathf.RoundToInt(soundValue * 100)}%";
    }
    
    protected override void SliderValueChanged(
        string controlName, float value)
    {
        switch (controlName)
        {
            case "MusicSlider":
                MusicMgr.Instance.ChangeBKMusicValue(value);

                GetControl<Text>("MusicValue").text =
                    $"{Mathf.RoundToInt(value * 100)}%";
                break;

            case "EffectsSlider":
                MusicMgr.Instance.ChangeSoundValue(value);

                GetControl<Text>("EffectsValue").text =
                    $"{Mathf.RoundToInt(value * 100)}%";
                break;
        }
    }
}
