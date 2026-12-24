using System.Globalization;

// 던전 표(SkiilDungeonTable 등) 한 줄입니다.
public class DungeonTemplate
{
    public int Level;
    public double BossHp;
    public int Reward;      // 클리어하거나 소탕할 때 받는 재화

    public DungeonTemplate(string[] values)
    {
        // 기기 언어와 관계없이 CSV의 숫자 표기를 기준으로 읽습니다.
        var culture = CultureInfo.InvariantCulture;
        Level = int.Parse(values[0], culture);
        BossHp = double.Parse(values[1], culture);
        Reward = int.Parse(values[2], culture);
    }
}
