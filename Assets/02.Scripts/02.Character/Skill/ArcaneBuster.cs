using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

// 마력구 한 개가 자신에게서 나온 여덟 발과 두 폭발을 끝까지 관리합니다.
public class ArcaneBuster : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [Header("분열과 회수")]
    [SerializeField] private Transform splitBurst;
    [SerializeField] private Transform arcaneShard;
    [SerializeField] private Transform recallNova;
    [SerializeField, Min(0.1f)] private float orbSpeed = 8f;
    [SerializeField, Min(0.1f)] private float spreadRadius = 2.35f;
    [SerializeField, Min(0.01f)] private float shardRadius = 0.12f;
    [SerializeField, Min(0.1f)] private float splitRadius = 1.1f;
    [SerializeField, Min(0.1f)] private float recallRadius = 1.4f;

    [Header("공격력 배수")]
    [SerializeField, Min(0)] private float splitDamage = 1f;
    [SerializeField, Min(0)] private float outwardDamage = 1f;
    [SerializeField, Min(0)] private float returnDamage = 1f;
    [SerializeField, Min(0)] private float recallDamage = 1f;

    [Header("효과음")]
    [SerializeField] private AudioClip shootSound;                  // 마력구를 발사할 때
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.5f;
    [SerializeField] private AudioClip splitSound;                  // 터지면서 8발로 갈라질 때
    [SerializeField, Range(0f, 1f)] private float splitVolume = 0.5f;
    [SerializeField] private AudioClip recallSound;                 // 마력탄이 돌아와 다시 폭발할 때
    [SerializeField, Range(0f, 1f)] private float recallVolume = 0.5f;

    public float SplitRadius => splitRadius;
    private const float TurnTime = 0.58f;
    private const float RecallTime = 1.15f;
    private readonly Transform[] shards = new Transform[8];
    private readonly Dictionary<MonsterController, uint> struck = new Dictionary<MonsterController, uint>();
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private ParticleSystem[] orbParticles;
    private TrailRenderer orbTrail;
    private Transform burst, nova;
    private SpawnPool pool;
    private SkillManager manager;
    private MonsterController target;
    private ContactFilter2D filter;
    private uint targetVersion;
    private Vector3 center;
    private double attack;
    private bool flying;
    private float elapsed;

    private void Awake()
    {
        orbParticles = GetComponentsInChildren<ParticleSystem>();
        orbTrail = GetComponentInChildren<TrailRenderer>();
    }

    public void Cast(SkillManager owner, SpawnPool skillPool, MonsterController enemy, double damage, LayerMask layer)
    {
        manager = owner;
        pool = skillPool;
        attack = damage;
        target = enemy;
        targetVersion = enemy.SpawnVersion;
        center = enemy.transform.position;
        filter.SetLayerMask(layer);
        filter.useTriggers = true;
        flying = true;
        elapsed = 0f;
        struck.Clear();
        orbTrail.Clear();
        orbTrail.emitting = true;
        foreach (var particle in orbParticles)
        {
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            particle.Play(false);
        }

        if (shootSound != null)
            SoundManager.Instance.SoundSfx(shootSound, shootVolume);
    }

    private void Update()
    {
        if (!manager || !manager.isActiveAndEnabled)
        {
            pool.Despawn(transform);
            return;
        }

        if (flying)
        {
            // 처치되거나 풀에서 재사용된 대상은 마지막으로 확인한 좌표까지만 추적합니다.
            if (target && target.IsTargetable && target.SpawnVersion == targetVersion)
                center = target.transform.position;

            // 목표가 움직이면 남은 비행 시간도 다시 계산합니다.
            cooldown.SetCastTimeLeft(Vector3.Distance(transform.position, center) / orbSpeed + RecallTime);
            transform.position = Vector3.MoveTowards(transform.position, center, orbSpeed * Time.deltaTime);
            if (transform.position == center)
                Split();
            return;
        }

        float previous = elapsed;
        elapsed += Time.deltaTime;
        if (previous < TurnTime)
            MoveShards(previous, Mathf.Min(elapsed, TurnTime), false);

        // 여덟 발이 공유하는 기록을 방향 전환 때 한 번만 비웁니다.
        if (previous < TurnTime && elapsed >= TurnTime)
            struck.Clear();
        if (elapsed > TurnTime && previous < RecallTime)
            MoveShards(Mathf.Max(previous, TurnTime), Mathf.Min(elapsed, RecallTime), true);

        // 룬 수축이 0.18초 걸리므로 폭발보다 먼저 재생합니다.
        if (previous < RecallTime - 0.18f && elapsed >= RecallTime - 0.18f)
            nova = pool.Spawn(recallNova, center, recallNova.rotation);

        if (previous < RecallTime && elapsed >= RecallTime)
        {
            ReturnShards();
            if (recallSound != null)
                SoundManager.Instance.SoundSfx(recallSound, recallVolume);
            Explode(recallRadius, recallDamage);
            cooldown.Finish();
        }

        // 마지막 잔광에는 피해를 주지 않습니다.
        if (elapsed >= RecallTime + 0.75f)
            pool.Despawn(transform);
    }

    private void Split()
    {
        flying = false;
        orbTrail.emitting = false;
        foreach (var particle in orbParticles)
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

        burst = pool.Spawn(splitBurst, center, splitBurst.rotation);
        if (splitSound != null)
            SoundManager.Instance.SoundSfx(splitSound, splitVolume);

        for (int i = 0; i < shards.Length; i++)
        {
            shards[i] = pool.Spawn(arcaneShard, center, arcaneShard.rotation);
            shards[i].GetComponentInChildren<TrailRenderer>().Clear();
        }

        // 최초 마력구 자체는 별도 피해를 주지 않습니다.
        Explode(splitRadius, splitDamage);
        struck.Clear();
    }

    private void MoveShards(float from, float to, bool returning)
    {
        // 프레임이 밀리더라도 곡선을 짧게 나누어 지나온 구간 전체를 검사합니다.
        while (from < to)
        {
            from = Mathf.Min(from + 1f / 30f, to);
            float progress = returning ? (from - TurnTime) / (RecallTime - TurnTime) : from / TurnTime;
            float distance = spreadRadius * (returning ? Mathf.Cos(progress * Mathf.PI * 0.5f)
                                                      : Mathf.Sin(progress * Mathf.PI * 0.5f));
            float angle = returning ? progress * 1.45f : 0f;
            for (int i = 0; i < shards.Length; i++)
            {
                // 45도 간격으로 펼치고, 돌아올 때만 같은 방향으로 휘어집니다.
                float rad = angle + i * Mathf.PI / 4f;
                Vector3 point = center + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * distance;
                Vector2 delta = point - shards[i].position;
                Physics2D.CircleCast(shards[i].position, shardRadius, delta.normalized, filter, hits, delta.magnitude);
                foreach (var hit in hits)
                    Hit(hit.collider, returning ? returnDamage : outwardDamage);
                shards[i].position = point;
            }
        }
    }

    private void Explode(float radius, float multiplier)
    {
        struck.Clear();
        Physics2D.OverlapCircle(center, radius, filter, contacts);
        foreach (var contact in contacts)
            Hit(contact, multiplier);
    }

    private void Hit(Collider2D contact, float multiplier)
    {
        var monster = contact.GetComponentInParent<MonsterController>();
        if (!monster || !monster.IsTargetable)
            return;
        if (struck.TryGetValue(monster, out uint version) && version == monster.SpawnVersion)
            return;

        struck[monster] = monster.SpawnVersion;
        // 마력 폭주 보너스는 AttackHit 내부에서 적용합니다.
        monster.AttackHit(attack * multiplier);
    }

    private void ReturnShards()
    {
        for (int i = 0; i < shards.Length; i++)
        {
            if (shards[i])
                pool.Despawn(shards[i]);
            shards[i] = null;
        }
    }

    // 전투 도중 마력구가 풀로 돌아가도 별도로 소환한 이펙트를 남기지 않습니다.
    private void OnDisable()
    {
        if (!pool || !pool.isActiveAndEnabled)
            return;
        ReturnShards();
        if (burst) pool.Despawn(burst);
        if (nova) pool.Despawn(nova);
        burst = nova = null;
        target = null;
        struck.Clear();
    }

    // Scene 뷰에서 아케인 버스터의 공격 범위를 표시합니다.
    private void OnDrawGizmosSelected()
    {
        // 최초 마력구 폭발 범위
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, splitRadius);

        // 분열탄이 퍼지는 최대 범위
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, spreadRadius);

        // 회수 후 최종 폭발 범위
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, recallRadius);
    }
}
