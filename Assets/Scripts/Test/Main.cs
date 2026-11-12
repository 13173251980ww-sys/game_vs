using UnityEngine;

public class Main : MonoBehaviour 
{
    void Start()
    {
        UIMgr.Instance.ShowPanel<LoginPanel>(E_UILayer.Bottom, (panel) =>
        {
            panel.PrintControls();
        });
    }

    public void HidePanel()
    {
        UIMgr.Instance.HidePanel<LoginPanel>(false);
    }
}