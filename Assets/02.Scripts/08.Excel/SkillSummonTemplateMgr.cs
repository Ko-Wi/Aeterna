using UnityEngine;

public class SkillSummonTemplateMgr : MUIBase<SkillSummonTemplate>
{
    public void OnDataLoad(string resource)
    {
        var file = Resources.Load<TextAsset>(resource);
        var rows = file.text.Split('\n');
        Clear();

        // 첫 줄은 열 이름이며 다른 테이블처럼 탭으로 구분합니다.
        for (int i = 1; i < rows.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(rows[i]))
                continue;

            var values = rows[i].TrimEnd('\r').Split('\t');
            AddTItem(new SkillSummonTemplate(values));
        }

        Resources.UnloadAsset(file);
    }

    public SkillSummonTemplate GetTemplate(int level)
    {
        foreach (var data in GetTList())
        {
            if (data.Level == level)
                return data;
        }
        return null;
    }
}
