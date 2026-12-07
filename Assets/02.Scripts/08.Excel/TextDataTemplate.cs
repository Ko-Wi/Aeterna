using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class TextDataTemplate
{
    public int Index;
    public string[] Content;

    public TextDataTemplate() { }

    public TextDataTemplate(string[] listValue)
    {
        SetUp(listValue);
    }

    public void SetUp(string[] listValue)
    {
        // Content 배열 크기를 유연하게 조정 (2개 요소로 초기화)
        Content = new string[10];

        // 배열 크기 확인
        if (listValue.Length < 1)
        {
            Debug.LogError("listValue 배열의 크기가 잘못되었습니다. 데이터 로드 실패.");
            return;
        }

        ushort wCount = 0;
        Index = Convert.ToInt32(listValue[wCount++]);

        // Content 배열 채우기
        for (int nCnt = 0; nCnt < Content.Length; ++nCnt)
        {
            // 배열 크기 초과 방지
            if (wCount < listValue.Length)
            {
                Content[nCnt] = listValue[wCount++];
            }
            else
            {
                Content[nCnt] = string.Empty; // 빈 값으로 초기화
            }
        }
        //Content = new string[2];

        //ushort wCount = 0;
        //Index = Convert.ToInt32(listValue[wCount++]);
        //for (int nCnt = 0; nCnt < Content.Length; ++nCnt)
        //{
        //    Content[nCnt] = listValue[wCount++];
        //}
    }
}