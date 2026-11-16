using System;

[Serializable]
public class OwnedCharactersResponse
{
    public OwnedCharacterItem[] characters;
}

[Serializable]
public class OwnedCharacterItem
{
    public int characterId;
    public int quantity;
}