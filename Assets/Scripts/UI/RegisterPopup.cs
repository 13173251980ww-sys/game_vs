public class RegisterPopup:BasePanel
{
    private string _account="";
    private string _password="";
    
    protected sealed override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "RegisterButton":
                UIMgr.Instance.HidePanel<RegisterPopup>();
                break;
        }
    }
    
    protected sealed override void InputFieldValueChanged(string controlName, string value)
    {
        switch (controlName)
        {
            case "AccountInput" :
                _account = value;
                break;
            case "PasswordInput" :
                _password = value;
                break;
        }
    }
}
