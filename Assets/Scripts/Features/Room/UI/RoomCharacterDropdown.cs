using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoomCharacterDropdown : Dropdown
{
    [NonSerialized] private bool _initialized;

    protected override void Start()
    {
        EnsureInitialized();
    }

    protected override GameObject CreateDropdownList(GameObject template)
    {
        EnsureInitialized();
        return base.CreateDropdownList(template);
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        // 当前 uGUI 版本在 Start 中创建列表淡入所需的 TweenRunner。
        base.Start();
        _initialized = true;
    }
}
