using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 请求角色持有数据，按筛选和排序结果展示角色卡片。
/// </summary>
public class CharacterPanel : BasePanel
{
    [SerializeField] private CharacterCatalog _characterCatalog;
    [SerializeField] private CharacterCard _cardPrefab;
    private OwnedCharacterItem[] _ownedCharacters;
    private int _refreshVersion;

    private void OnEnable()
    {
        EventCenter.Instance.AddListener<int>(E_EventType.E_OwnedCharactersChanged, OnOwnedCharactersChanged);
    }

    private void OnDisable()
    {
        EventCenter.Instance.RemoveListener<int>(E_EventType.E_OwnedCharactersChanged, OnOwnedCharactersChanged);
    }

    private void OnOwnedCharactersChanged(int _) => Refresh();
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "ExitButton":
                UIMgr.Instance.HidePanel<CharacterPanel>();
                break;
        }
    }
    
    protected override void DropdownValueChanged(string controlName, int value)
    {
        switch (controlName)
        {
            case "FilterDropdown":
                if (_ownedCharacters != null)
                    SetCharacterInfo();
                break;
            case "SortDropdown":
                if (_ownedCharacters != null)
                    SetCharacterInfo();
                break;
        }
    }
    
    /// <summary>
    /// 根据筛选和排序结果重新生成角色卡片。
    /// </summary>
    private void SetCharacterInfo()
    {
        if (this == null || _ownedCharacters == null)
            return;
        
        int filterIndex = GetControl<Dropdown>("FilterDropdown")?.value ?? 0;
        int sortIndex = GetControl<Dropdown>("SortDropdown")?.value ?? 0;

        // 先筛选再排序，使用结果重建卡片列表。
        var characters = FilterCharacters(filterIndex);
        SortCharacters(characters, sortIndex);
        
        var inventory = GetControl<ScrollRect>("CharacterInventory");
        if (inventory == null || inventory.content == null)
            return;

        var content = inventory.content;

        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        
        int cardCount = 0;
        
        foreach (var item in characters)
        {
            var character = _characterCatalog.FindById(item.characterId);
            if (character == null)
                continue;

            for (int i = 0; i < item.quantity; i++)
            {
                var card = Instantiate(_cardPrefab, content, false);
                card.SetCardInfo(character);
                card.ShowMe();
                cardCount++;
            }
        }

        var countText = GetControl<Text>("CharacterCount");
        if (countText != null)
            countText.text = $"{cardCount} 张卡片";
    }
    
    public override void ShowMe()
    {
        base.ShowMe();
        Refresh();
    }
    
    /// <summary>
    /// 请求已拥有角色，并忽略过期的异步响应。
    /// </summary>
    public void Refresh()
    {
        int version = ++_refreshVersion;
        NetWorkMgr._httpAPI.Get<OwnedCharactersResponse>(
            "/api/characters/owned",
            response =>
            {
                if (version == _refreshVersion)
                    OnOwnedCharactersLoaded(response);
            });
    }
    
    /// <summary>
    /// 保存服务端返回的持有数据并更新界面。
    /// </summary>
    private void OnOwnedCharactersLoaded(OwnedCharactersResponse response)
    {
        if (this == null || response?.characters == null)
            return;
        
        _ownedCharacters = response.characters;
        
        SetCharacterInfo();
    }
    
    /// <summary>
    /// 根据筛选选项生成角色列表。
    /// </summary>
    private List<OwnedCharacterItem> FilterCharacters(int filterIndex)
    {
        var result = new List<OwnedCharacterItem>();
        
        foreach (var item in _ownedCharacters)
        {
            bool isGunmu = item.characterId == 9999;
            
            //其他角色
            if (filterIndex == 1 && isGunmu)
                continue;
            
            //棍木
            if (filterIndex == 2 && !isGunmu)
                continue;
            
            result.Add(item);
        }
        
        return result;
    }
    
    /// <summary>
    /// 根据选项按角色 ID 或名称排序。
    /// </summary>
    private void SortCharacters(List<OwnedCharacterItem> characters, int sortIndex)
    {
        var comparer = System.StringComparer.CurrentCultureIgnoreCase;
        
        characters.Sort((left, right) =>
        {
            if (sortIndex == 0)
                return left.characterId.CompareTo(right.characterId);
            
            var leftName = _characterCatalog.FindById(left.characterId)?.displayName;
            var rightName = _characterCatalog.FindById(right.characterId)?.displayName;
            
            int result;

            if (sortIndex == 2)
            {
                //名称降序
                result = comparer.Compare(rightName, leftName);
            }
            else
            {
                //名称升序
                result = comparer.Compare(leftName, rightName);
            }
            
            return result;
        });
    }
}
