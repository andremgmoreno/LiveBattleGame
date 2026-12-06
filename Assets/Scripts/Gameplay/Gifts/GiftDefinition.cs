using System;

[Serializable]
public class GiftDefinition
{
    public string giftName;
    public string giftId;

    public FighterSide team;
    public GiftAction action;

    public int points;
}