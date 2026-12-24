using PathologicalGames;
using UnityEngine;

public class AstralBit : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [SerializeField] private AstralMissile missile;
    [SerializeField] private Vector2 offset = new Vector2(0.74f, 0.27f);

    [Header("효과음")]
    [SerializeField] private AudioClip shootSound;                  // 0.5초마다 마력탄을 쏠 때
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.5f;

    private const float FireInterval = 0.5f;
    private Transform crystal;
    private Transform flash;
    private ParticleSystem fragments;
    private SkillManager manager;
    private SpawnPool pool;
    private Transform caster;
    private float startTime;
    private float duration;
    private int lastShot;

    private void Awake()
    {
        crystal = transform.Find("Blue");
        flash = crystal.Find("Flash");
        fragments = transform.Find("BlueBurst").GetComponent<ParticleSystem>();
    }

    public void Cast(SkillManager owner, SpawnPool skillPool, Transform point, float duration)
    {
        this.duration = duration;
        manager = owner;
        pool = skillPool;
        caster = point;
        startTime = Time.time;
        lastShot = -1;
        fragments.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        crystal.gameObject.SetActive(true);
        Tick(0f);
    }

    private void LateUpdate()
    {
        if (caster)
            Tick(Time.time - startTime);
    }

    private void Tick(float elapsed)
    {
        if (elapsed >= duration)
        {
            // 이미 날아간 미사일은 유지하고 크리스탈만 파편으로 바꿉니다.
            if (crystal.gameObject.activeSelf)
            {
                fragments.transform.position = crystal.position;
                crystal.gameObject.SetActive(false);
                cooldown.Finish();
                fragments.Play();
            }
            if (elapsed >= duration + 0.4f) pool.Despawn(transform);
            return;
        }

        // 캐릭터 왼쪽에 청색 크리스탈 하나만 띄웁니다.
        transform.position = caster.position;
        crystal.localPosition = new Vector3(-offset.x, offset.y + Mathf.Sin(elapsed * 4f) * 0.1f, 0f);
        float pulse = Mathf.Repeat(elapsed + FireInterval * 0.5f, FireInterval) - FireInterval * 0.5f;
        flash.localScale = Vector3.one * Mathf.Clamp01(1f - Mathf.Abs(pulse) * 9f);

        // 소환 즉시 한 발, 이후 0.5초마다 한 발씩 발사합니다. 놓친 회차는 보충하지 않습니다.
        int shot = Mathf.FloorToInt(elapsed / FireInterval);
        if (shot == lastShot)
            return;

        lastShot = shot;
        var enemy = manager.FindSkillTarget();
        if (!enemy)
            return;

        // 매 발사 시점의 공격력과 수정구 레벨을 적용합니다.
        double damage = manager.GetSkillDamage(SkillType.AstralBit);
        var projectile = pool.Spawn(missile.transform, crystal.position, Quaternion.identity);
        projectile.GetComponent<AstralMissile>().Fire(manager, pool, enemy, damage);

        if (shootSound != null)
            SoundManager.Instance.SoundSfx(shootSound, shootVolume);
    }
}
