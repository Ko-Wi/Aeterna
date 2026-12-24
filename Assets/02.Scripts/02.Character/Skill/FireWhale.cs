using PathologicalGames;
using UnityEngine;

public class FireWhale : SummonSkill
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [SerializeField] private LineRenderer marker;
    [Tooltip("낙하 지점에 빨간 테두리를 표시합니다.")]
    [SerializeField] private bool showLandingMarker = false;
    [SerializeField] private ParticleSystem flames;
    [UnityEngine.Serialization.FormerlySerializedAs("riseCracks")]
    [SerializeField] private ParticleSystem summonCircle;
    [SerializeField] private ParticleSystem fireTrail;
    [SerializeField] private float jumpHeight = 1.8f;
    [SerializeField] private float landingScale = 2f;

    [Header("효과음")]
    [SerializeField] private AudioClip riseSound;                   // 고래가 솟아오를 때
    [SerializeField, Range(0f, 1f)] private float riseVolume = 0.5f;
    [SerializeField] private AudioClip landSound;                   // 고래가 내려찍을 때
    [SerializeField, Range(0f, 1f)] private float landVolume = 0.5f;

    private Vector3 origin;
    private Vector3 landing;
    private float side;

    public float HitRadius => radius;
    public float LandingScale => landingScale;   // 내려찍을 때의 피해 배율(설명 문구에도 사용)
    protected override float FadeTime => 0.35f;

    public void Cast(SkillManager owner, SpawnPool skillPool, double attack, LayerMask layer)
    {
        Begin(owner, skillPool, attack, layer);
        // 소환수 애니메이션은 초당 12프레임이며 첫 프레임부터 재생됩니다.
        cooldown.SetCastTimeLeft(11f / 12f);
        origin = landing = transform.position;
        side = 1f;
        flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        summonCircle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fireTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        // 소환 즉시 마법진을 표시하고, 낙하 지점에만 기존 표식을 사용합니다.
        marker.enabled = false;
        summonCircle.Play(true);
        Animate(0f);
    }

    private void ShowMarker(Vector3 center)
    {
        marker.transform.position = center;
        marker.transform.localScale = Vector3.one * radius;
        marker.enabled = showLandingMarker;
    }

    protected override void OnFrame(int cycle, int frame)
    {
        if (frame == 3)
        {
            // 마법진은 출발 지점에 남고 화염 잔상만 고래를 따라갑니다.
            fireTrail.Play(true);
            if (riseSound != null)
                SoundManager.Instance.SoundSfx(riseSound, riseVolume);
            HitArea(origin, radius, damage * damageScale);
        }
        else if (frame == 7)
        {
            // 낙하 지점은 한 번만 결정합니다. 이후 몬스터가 이동해도 표식은 고정됩니다.
            landing = manager.FindWhaleLanding(origin, radius);
            body.flipX = landing.x < origin.x;
            side = body.flipX ? -1f : 1f;
            ShowMarker(landing);
        }
        else if (frame == 12)
        {
            marker.enabled = false;
            transform.position = landing;
            fireTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            flames.Play(true);
            if (landSound != null)
                SoundManager.Instance.SoundSfx(landSound, landVolume);
            HitArea(landing, radius, damage * landingScale);
            cooldown.Finish();
        }
    }

    protected override void Animate(float elapsed)
    {
        // 같은 자리로 내려와도 정점까지 솟아오릅니다. 마지막 프레임은 머리를 표식에 맞춥니다.
        float rise = Mathf.Clamp01(elapsed * 2f);
        float fall = Mathf.Clamp01((elapsed - 0.5f) * 12f / 5f);
        float height = jumpHeight * (rise * (2f - rise) - fall * fall);
        Vector3 center = Vector3.Lerp(origin, landing, Mathf.SmoothStep(0f, 1f, fall));
        Vector3 headOffset = new Vector3(-0.2f * side, 0.51f, 0f);
        body.transform.position = center + Vector3.up * height + headOffset * fall;
        body.enabled = elapsed < 1f;
    }
}
