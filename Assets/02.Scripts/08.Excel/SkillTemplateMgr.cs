using UnityEngine;

public class SkillTemplateMgr : MUIBase<SkillTemplate>
{
    public void OnDataLoad(string resource)
    {
        var file = Resources.Load<TextAsset>(resource);
        var rows = file.text.Split('\n');
        Clear();

        // 첫 줄은 열 이름이며 기존 장비 테이블처럼 탭으로 구분합니다.
        for (int i = 1; i < rows.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(rows[i]))
                continue;

            var values = rows[i].TrimEnd('\r').Split('\t');
            AddTItem(new SkillTemplate(values));
        }

        Resources.UnloadAsset(file);
    }

    public SkillTemplate GetTemplate(int index)
    {
        foreach (var skill in GetTList())
        {
            if (skill.Index == index)
                return skill;
        }
        return null;
    }
}
