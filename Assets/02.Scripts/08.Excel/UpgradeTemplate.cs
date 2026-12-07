using System;

public class UpgradeTemplate
{
    public int Index;
    public float Cost;
    public int UpgradeCnt;
    public float TotalCost;
    public float Time;

    public float Common, Magic, Rare, Heroic, Legendary, Unique, Mythic, Ancient, Abyssal, Genesis;

    public UpgradeTemplate() { }

    public UpgradeTemplate(string[] listValue)
    {
        SetUp(listValue);
    }

    public void SetUp(string[] listValue)
    {
        ushort wCount = 0;

        Index = Convert.ToInt32(listValue[wCount++]);
        Cost = Convert.ToSingle(listValue[wCount++]);
        UpgradeCnt = Convert.ToInt32(listValue[wCount++]);

        TotalCost = Convert.ToSingle(listValue[wCount++]);
        Time = Convert.ToSingle(listValue[wCount++]);

        Common = Convert.ToSingle(listValue[wCount++]);
        Magic = Convert.ToSingle(listValue[wCount++]);
        Rare = Convert.ToSingle(listValue[wCount++]);
        Heroic = Convert.ToSingle(listValue[wCount++]);
        Legendary = Convert.ToSingle(listValue[wCount++]);
        Unique = Convert.ToSingle(listValue[wCount++]);
        Mythic = Convert.ToSingle(listValue[wCount++]);
        Ancient = Convert.ToSingle(listValue[wCount++]);
        Abyssal = Convert.ToSingle(listValue[wCount++]);
        Genesis = Convert.ToSingle(listValue[wCount++]);
    }
}