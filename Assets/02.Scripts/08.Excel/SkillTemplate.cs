using System.Globalization;

// SkillTable의 index와 동일합니다. 프리팹 선언 순서와는 무관합니다.
public enum SkillType
{
    None = -1,

    WaterBolt = 0,
    EarthExplosion = 1,
    ChainLightning = 2,
    Starfall = 3,
    IceField = 4,
    MagicPotion = 5,
    Dice = 6,
    SpaceShatter = 7,
    CrystalVolley = 8,
    Inferno = 9,
    MagicClaw = 10,
    MagicOverdrive = 11,
    FireWhale = 12,
    ShadowDevourer = 13,
    ArcaneBuster = 14,
    ThunderPhoenix = 15,
    Eclipse = 16,
    AstralBit = 17
}

public class SkillTemplate
{
    public int Index;
    public float Cooltime;
    public float DuringCasting;
    public float InitialCooltime;
    public double RetentionEffect;
    public double RetentionUpValue;
    public double SkillDmg;
    public double SkillAddDmg;
    public int RetentionGrowthType;

    public SkillTemplate(string[] values)
    {
        // 기기 언어와 관계없이 소수점은 CSV의 마침표를 기준으로 읽습니다.
        var culture = CultureInfo.InvariantCulture;
        Index = int.Parse(values[0], culture);
        // 이름(1열)과 설명(2열)은 TextTable에서 언어별로 가져오므로 읽지 않습니다.
        Cooltime = float.Parse(values[3], culture);
        DuringCasting = float.Parse(values[4], culture);
        InitialCooltime = float.Parse(values[5], culture);
        RetentionEffect = double.Parse(values[6], culture);
        RetentionUpValue = double.Parse(values[7], culture);
        SkillDmg = double.Parse(values[8], culture);
        SkillAddDmg = double.Parse(values[9], culture);
        RetentionGrowthType = int.Parse(values[10], culture);
    }

    // 1레벨은 기본값을 사용하고 2레벨부터 증가량을 더합니다.
    public double GetSkillValue(int level)
    {
        if (level <= 0)
            return 0;

        return SkillDmg + SkillAddDmg * (System.Math.Min(level, 100) - 1);
    }

    // 스킬을 보유하기만 해도 오르는 공격력입니다.
    // RetentionGrowthType 0은 레벨마다 고정 수치를, 1은 %를 복리로 더합니다.
    public double GetRetentionValue(int level)
    {
        if (level <= 0)
            return 0;

        int grownLevel = System.Math.Min(level, 100) - 1;

        if (RetentionGrowthType == 0)
            return RetentionEffect + RetentionUpValue * grownLevel;

        double value = RetentionEffect * System.Math.Pow(1d + RetentionUpValue / 100d, grownLevel);
        return System.Math.Round(value, System.MidpointRounding.AwayFromZero);
    }
}
