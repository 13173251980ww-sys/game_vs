using System.Collections.Generic;
using Features.Character;
using UnityEngine;
using UnityEngine.UI;

public class CharacterPanel : BasePanel
{
    [SerializeField] private CharacterCatalog _characterCatalog;
    [SerializeField] private CharacterCard _cardPrefab;
    private OwnedCharacterItem[] _ownedCharacters;
    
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
    
    private void SetCharacterInfo()
    {
        if (this == null || _ownedCharacters == null)
            return;
        
        int filterIndex = GetControl<Dropdown>("FilterDropdown")?.value ?? 0;
        int sortIndex = GetControl<Dropdown>("SortDropdown")?.value ?? 0;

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
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);
        Refresh();
    }
    
    public void Refresh()
    {
        NetWorkMgr._httpAPI.Get<OwnedCharactersResponse>(
            "/api/characters/owned",
            OnOwnedCharactersLoaded);
    }
    
    private void OnOwnedCharactersLoaded(OwnedCharactersResponse response)
    {
        if (this == null || response?.characters == null)
            return;
        
        _ownedCharacters = response.characters;
        
        SetCharacterInfo();
    }
    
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
