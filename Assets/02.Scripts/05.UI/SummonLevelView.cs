using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스킬 소환 레벨과 다음 레벨까지 남은 소환 횟수를 보여 줍니다. (화면 표시 전용)
public class SummonLevelView : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Slider progressBar;

    // level: 현재 소환 레벨, current: 이번 레벨에서 누적한 소환 횟수, required: 다음 레벨까지 필요한 횟수
    public void Set(int level, int current, int required)
    {
        if (levelText != null)
            levelText.text = $"Lv.{level}";

        if (progressText != null)
            progressText.text = required > 0 ? $"{current}/{required}" : "MAX";

        if (progressBar != null)
            progressBar.value = required > 0 ? Mathf.Clamp01((float)current / required) : 1f;
    }
}
