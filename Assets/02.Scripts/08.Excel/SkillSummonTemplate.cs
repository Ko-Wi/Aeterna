using System.Globalization;

// SkillSummonTable 한 줄입니다.
// 소환 확률은 스킬 소환 레벨로, SkillEnhancement는 스킬 레벨로 찾습니다.
public class SkillSummonTemplate
{
    public int Level;
    public int NextCnt;             // 다음 소환 레벨까지 필요한 소환 횟수
    public int TotalCnt;            // 누적 소환 횟수 (확인용)
    public float[] GradeRates;      // Common ~ Unique 순서의 확률(%)
    public int SkillEnhancement;    // 이 레벨의 스킬을 강화할 때 필요한 수량

    public const int GradeCount = 6;
    public const int SkillsPerGrade = 3;    // SkillTable은 등급별로 세 스킬씩 등록되어 있습니다.

    public SkillSummonTemplate(string[] values)
    {
        // 기기 언어와 관계없이 소수점은 CSV의 마침표를 기준으로 읽습니다.
        var culture = CultureInfo.InvariantCulture;
        Level = int.Parse(values[0], culture);
        NextCnt = int.Parse(values[1], culture);
        TotalCnt = int.Parse(values[2], culture);

        GradeRates = new float[GradeCount];
        for (int i = 0; i < GradeCount; i++)
            GradeRates[i] = float.Parse(values[3 + i], culture);

        SkillEnhancement = int.Parse(values[3 + GradeCount], culture);
    }
}
