using UnityEngine;

// 던전 보스가 맞을 때 움찔거리고, 체력이 일정량 줄 때마다 무릎을 꿇는 연출을 담당합니다.
// 플레이어를 공격하지 않는 보스이므로, 때리는 맛은 이 스크립트가 만듭니다.
public class BossHitReaction : MonoBehaviour
{
    private static readonly int KneelTrigger = Animator.StringToHash("Kneel");
    private static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");

    [Header("움찔거림")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private float flinchDistance = 0.14f; // 뒤로 밀리는 거리
    [SerializeField] private float flinchTime = 0.15f;     // 제자리로 돌아오는 시간
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.45f; // 하얗게 번쩍이는 세기

    [Header("무릎 꿇기 (남은 체력 비율, 큰 값부터)")]
    [SerializeField] private float[] kneelHpRatios = { 0.67f, 0.34f };
    [SerializeField] private float kneelDamageMultiplier = 1.5f; // 무릎 꿇은 동안 받는 피해 배율 (1이면 변화 없음)

    [Header("이펙트 (평소에는 꺼 둡니다)")]
    [SerializeField] private GameObject breakEffect;  // 무릎 꿇거나 쓰러질 때 튀는 돌
    [SerializeField] private GameObject stunEffect;   // 무릎 꿇은 동안 머리 위에 도는 별
    [SerializeField] private GameObject debrisEffect; // 한 번 무너진 뒤 계속 떨어지는 돌 부스러기

    private Animator anim;
    private MaterialPropertyBlock block;
    private Vector3 bodyPosition;
    private float flinchTimer;
    private int kneelIndex; // 다음에 무릎 꿇을 kneelHpRatios 순서
    private bool isKneeling;

    public float DamageMultiplier => isKneeling ? kneelDamageMultiplier : 1f;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        block = new MaterialPropertyBlock();
        bodyPosition = body.transform.localPosition;
    }

    private void Update()
    {
        if (flinchTimer <= 0f)
            return;

        flinchTimer -= Time.deltaTime;
        SetFlinch(Mathf.Clamp01(flinchTimer / flinchTime));
    }

    // 소환될 때마다 처음 상태로 되돌립니다. (풀에서 재사용되므로 필요)
    public void ResetReaction()
    {
        kneelIndex = 0;
        anim.ResetTrigger(KneelTrigger);
        StopReaction();
        breakEffect.SetActive(false);
    }

    // 피해를 받고 살아 있을 때 호출합니다.
    public void OnHit(float hpRatio)
    {
        // 여러 스킬이 동시에 맞아도 떨리기만 하지 않도록, 움찔거림이 끝난 뒤에 다시 시작합니다.
        if (flinchTimer <= 0f)
            flinchTimer = flinchTime;

        if (isKneeling || kneelIndex >= kneelHpRatios.Length || hpRatio > kneelHpRatios[kneelIndex])
            return;

        // 한 번에 여러 구간을 넘긴 큰 피해는 무릎 꿇기 한 번으로 처리합니다.
        while (kneelIndex < kneelHpRatios.Length && hpRatio <= kneelHpRatios[kneelIndex])
            kneelIndex++;

        isKneeling = true;
        anim.SetTrigger(KneelTrigger);
        PlayBreakEffect();
        stunEffect.SetActive(true);
        debrisEffect.SetActive(true);
    }

    // 쓰러질 때 호출합니다.
    public void OnDeath()
    {
        StopReaction();
        PlayBreakEffect();
    }

    // StoneGolem_Kneel 애니메이션 마지막 이벤트에서 호출합니다.
    public void OnKneelEnd()
    {
        isKneeling = false;
        stunEffect.SetActive(false);
    }

    private void StopReaction()
    {
        isKneeling = false;
        flinchTimer = 0f;
        SetFlinch(0f);
        stunEffect.SetActive(false);
        debrisEffect.SetActive(false);
    }

    private void PlayBreakEffect()
    {
        // 껐다 켜면 파티클이 처음부터 다시 재생됩니다.
        breakEffect.SetActive(false);
        breakEffect.SetActive(true);
    }

    // amount 1: 가장 많이 밀리고 하얀 상태, 0: 원래 상태
    private void SetFlinch(float amount)
    {
        // 플레이어가 왼쪽에 있으므로 오른쪽으로 밀립니다.
        body.transform.localPosition = bodyPosition + Vector3.right * (flinchDistance * amount);

        body.GetPropertyBlock(block);
        block.SetFloat(FlashAmount, flashStrength * amount);
        body.SetPropertyBlock(block);
    }
}
