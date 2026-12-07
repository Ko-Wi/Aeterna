using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

public class TextDataTemplateMgr : MUIBase<TextDataTemplate>
{
    string TextResource;
    bool flagDataLoad;

    private Dictionary<int, TextDataTemplate> templateDictionary = new Dictionary<int, TextDataTemplate>();

    public TextDataTemplateMgr()
    {
        flagDataLoad = false;
    }

    static public string ReadFile(string FileName)
    {
        TextAsset TextAsset = (TextAsset)Resources.Load(FileName, typeof(TextAsset));
        if (TextAsset == null) return "";

        byte[] bytes = Encoding.UTF8.GetBytes(TextAsset.ToString());
        string sZData = Encoding.UTF8.GetString(bytes);

        //byte[] bytes = TextAsset.bytes;
        //UTF8Encoding pUTF8 = new UTF8Encoding(true);
        //string sZData = pUTF8.GetString(bytes);

        Resources.UnloadAsset(TextAsset);

        return sZData;
    }

    public void OnDataLoad(string _textResource)
    {
        // 리소스가 비어있는 경우 아무 작업도 하지 않음
        if (string.IsNullOrEmpty(_textResource)) return;

        // 기존 텍스트 리소스와 다르면 새로 로드
        if (TextResource != _textResource)
        {
            TextResource = _textResource;
            templateDictionary.Clear(); // 이전 데이터를 삭제
        }
        else if (flagDataLoad)
        {
            return; // 이미 데이터가 로드되었으면 처리 중단
        }

        // 데이터 읽기
        string Data = ReadFile(_textResource);
        if (!string.IsNullOrEmpty(Data))
        {
            string[] rows = Data.Trim().Split('\n', System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < rows.Length; i++)
            {
                string[] columns = rows[i].Trim().Split('\t');
                if (columns.Length > 0)
                {
                    columns[^1] = columns[^1].TrimEnd('\r'); // 마지막 항목 줄바꿈 제거
                    var template = new TextDataTemplate(columns);
                    templateDictionary[template.Index] = template; // Dictionary에 저장
                }
            }
        }

        flagDataLoad = true; // 데이터 로드 플래그 설정
    }
    public TextDataTemplate GetTemplate(int _Index)
    {
        // Dictionary에서 바로 검색
        if (templateDictionary.TryGetValue(_Index, out var template))
            return template;

        return null; // 없으면 null 반환
    }
}