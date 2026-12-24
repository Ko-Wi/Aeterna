using UnityEngine;

// 풀에서 꺼내 쓰지 않는 버프 스킬(마력 포션 등)의 이펙트에 붙여 효과음을 지정합니다.
// 이펙트는 씬 시작 때 잠깐 켜지므로 OnEnable이 아니라 스킬을 쓸 때 직접 호출합니다.
public class SkillSound : MonoBehaviour
{
    [Header("효과음")]
    [SerializeField] private AudioClip castSound;                // 스킬을 사용할 때
    [SerializeField, Range(0f, 1f)] private float castVolume = 0.5f;

    public void PlayCastSound()
    {
        if (castSound != null)
            SoundManager.Instance.SoundSfx(castSound, castVolume);
    }
}
