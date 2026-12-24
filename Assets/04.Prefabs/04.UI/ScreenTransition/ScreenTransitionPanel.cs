using UnityEngine;
using UnityEngine.Events;

// 부모 패널 영역 안에서 덮기와 걷기 애니메이션을 재생합니다.
[RequireComponent(typeof(RectTransform), typeof(Animator))]
public sealed class ScreenTransitionPanel : MonoBehaviour
{
    [SerializeField] private UnityEvent covered = new UnityEvent();
    [SerializeField] private UnityEvent revealed = new UnityEvent();

    private Animator animator;

    public Animator _animPet;
    [SerializeField] private string[] animationNames;

    private void OnEnable()
    {
        animator = GetComponent<Animator>();
    }

    // 비활성 상태에서도 호출할 수 있습니다.
    public void PlayCover()
    {
        gameObject.SetActive(true);
        animator.Play("Base Layer.Cover", 0, 0f);
        animator.Update(0f);
    }

    public void PlayReveal()
    {
        gameObject.SetActive(true);
        animator.Play("Base Layer.Reveal", 0, 0f);
        animator.Update(0f);
    }

    // Cover의 마지막 프레임: 부모 패널 영역이 완전히 가려졌을 때 호출됩니다.
    public void OnCoverComplete()
    {
        // 던전 입장이나 퇴장 중이라면 스테이지 후퇴 대신 맵을 바꿉니다.
        if (!DungeonManager.Instance.OnScreenCovered())
            SpawnManager.Instance.RetreatStage();

        covered.Invoke();
    }

    // Reveal의 마지막 프레임: 클릭 차단 UI를 끈 다음 완료를 알립니다.
    public void OnRevealComplete()
    {
        gameObject.SetActive(false);
        revealed.Invoke();
    }

    public void PlayRandomAnimation()
    {
        if (_animPet == null)
            return;

        if (animationNames == null || animationNames.Length == 0)
            return;

        int randomIndex = Random.Range(0, animationNames.Length);

        string animName = animationNames[randomIndex];

        _animPet.Play(animationNames[randomIndex], 0, 0f);
    }
}
