using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoomCharacterSelectionController : IDisposable
{
    private readonly CharacterCatalog _characterCatalog;
    private readonly Dropdown _hostDropdown;
    private readonly Dropdown _guestDropdown;
    private readonly Action _selectionSaved;
    private int _roomId;
    private bool _battleActive;
    private bool _disposed;
    private Dropdown _myCharacterDropdown;
    private int _selectedCharacterId;
    private int _characterLoadVersion;
    private int _selectionRequestVersion;
    private bool _isSavingCharacter;
    private readonly List<int> _characterOptionIds = new();


    public RoomCharacterSelectionController(CharacterCatalog catalog,
        Dropdown hostDropdown, Dropdown guestDropdown, Action selectionSaved)
    {
        _characterCatalog = catalog;
        _hostDropdown = hostDropdown;
        _guestDropdown = guestDropdown;
        _selectionSaved = selectionSaved;
    }

    public void SetRoomInfo(int roomId, RoomMemberResponse host,
        RoomMemberResponse guest, bool isHost)
    {
        if (_disposed)
            return;

        bool roomChanged = _roomId != roomId;
        _roomId = roomId;
        var previousDropdown = _myCharacterDropdown;
        bool isGuest = guest != null && guest.username == AuthSession.Username;
        _myCharacterDropdown = isHost ? _hostDropdown : isGuest ? _guestDropdown : null;
        bool dropdownChanged = previousDropdown != _myCharacterDropdown;
        if (roomChanged || dropdownChanged)
        {
            _isSavingCharacter = false;
            _selectionRequestVersion++;
        }

        _hostDropdown.interactable = false;
        _guestDropdown.interactable = false;
        _guestDropdown.gameObject.SetActive(guest != null);

        if (!isHost)
            ShowOtherMemberCharacter(_hostDropdown, host?.selectedCharacterId ?? 0);
        if (!isGuest && guest != null)
            ShowOtherMemberCharacter(_guestDropdown, guest.selectedCharacterId);

        var localMember = isHost ? host : isGuest ? guest : null;
        if (!_isSavingCharacter)
            _selectedCharacterId = localMember?.selectedCharacterId ?? 0;

        if (roomChanged || dropdownChanged)
            LoadOwnedCharacters();

        UpdateMyCharacterDropdown();
    }

    public void SetBattleActive(bool active)
    {
        _battleActive = active;
        UpdateMyCharacterDropdown();
    }

    public void Dispose()
    {
        _disposed = true;
        _characterLoadVersion++;
        _selectionRequestVersion++;
    }

    public void Select(string controlName, int value)
    {
        if (_disposed || _myCharacterDropdown == null || controlName != _myCharacterDropdown.name ||
            !_myCharacterDropdown.interactable || value < 0 || value >= _characterOptionIds.Count)
            return;

        int characterId = _characterOptionIds[value];
        if (characterId == 0 || characterId == _selectedCharacterId)
        {
            UpdateMyCharacterDropdown();
            return;
        }

        int roomId = _roomId;
        int version = ++_selectionRequestVersion;
        _isSavingCharacter = true;
        _myCharacterDropdown.interactable = false;
        NetWorkMgr._httpAPI.Put<RoomMemberResponse>(
            $"/api/rooms/{roomId}/character",
            new SelectCharacterRequest { characterId = characterId },
            response => CompleteCharacterSelection(roomId, version, response),
            _ => CompleteCharacterSelection(roomId, version, null));
    }

    private void CompleteCharacterSelection(int roomId, int version, RoomMemberResponse response)
    {
        if (_disposed || _roomId != roomId || _selectionRequestVersion != version)
            return;

        _isSavingCharacter = false;
        if (response != null)
            _selectedCharacterId = response.selectedCharacterId;

        UpdateMyCharacterDropdown();
        if (response != null)
            _selectionSaved?.Invoke();
    }

    private void UpdateMyCharacterDropdown()
    {
        if (_disposed || _myCharacterDropdown == null)
            return;

        int selectedIndex = _characterOptionIds.IndexOf(_selectedCharacterId);
        _myCharacterDropdown.SetValueWithoutNotify(Mathf.Max(0, selectedIndex));
        _myCharacterDropdown.RefreshShownValue();
        _myCharacterDropdown.interactable = !_isSavingCharacter && !_battleActive && _characterOptionIds.Count > 1;
    }

    private void LoadOwnedCharacters()
    {
        int version = ++_characterLoadVersion;
        _characterOptionIds.Clear();
        if (_disposed || _myCharacterDropdown == null)
            return;

        int roomId = _roomId;
        _myCharacterDropdown.interactable = false;

        NetWorkMgr._httpAPI.Get<OwnedCharactersResponse>(
            "/api/characters/owned",
            response =>
            {
                if (_disposed || _roomId != roomId ||
                    version != _characterLoadVersion ||
                    _myCharacterDropdown == null ||
                    response?.characters == null)
                {
                    return;
                }

                var options = new List<string> { "请选择角色" };
                var addedIds = new HashSet<int>();

                _characterOptionIds.Add(0);

                foreach (var item in response.characters)
                {
                    if (item == null || item.quantity <= 0)
                        continue;

                    var character = _characterCatalog.FindById(item.characterId);

                    if (character == null || !character.canBattle || !addedIds.Add(item.characterId))
                        continue;

                    options.Add(character.displayName);
                    _characterOptionIds.Add(item.characterId);
                }

                if (options.Count == 1)
                    options[0] = "暂无可出战角色";

                _myCharacterDropdown.ClearOptions();
                _myCharacterDropdown.AddOptions(options);
                UpdateMyCharacterDropdown();
            });
    }

    private void ShowOtherMemberCharacter(Dropdown dropdown, int characterId)
    {
        string label = characterId > 0
            ? _characterCatalog.FindById(characterId)?.displayName ?? $"角色 {characterId}"
            : "未选择角色";
        if (dropdown.options.Count == 1 && dropdown.options[0].text == label)
            return;
        dropdown.ClearOptions();
        dropdown.AddOptions(new List<string> { label });
    }
}
