using System.Collections;
using PathologicalGames;
using UnityEngine;

[RequireComponent(typeof(AreaDamageSkill))]
public class Inferno : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [Header("추적 및 피해")]
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(0.01f)] private float hitInterval = 0.5f;

    private AreaDamageSkill areaDamage;
    private ParticleSystem loop;

    private void Awake()
    {
        areaDamage = GetComponent<AreaDamageSkill>();
        // 자식 회오리의 루트 파티클을 한 번만 찾아 사용합니다.
        loop = GetComponentInChildren<ParticleSystem>(true);
    }

    public void Init(SpawnPool pool, MonsterController target, double damage, LayerMask targets, float duration)
    {
        // 풀에서 다시 꺼낼 때 이전 잔상을 지우고 즉시 재생합니다.
        loop.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        loop.Play(true);
        StartCoroutine(TrackAndAttack(pool, target, damage, targets, duration));
    }

    private IEnumerator TrackAndAttack(SpawnPool pool, MonsterController target, double damage, LayerMask targets, float duration)
    {
        // 추적 중 풀에서 재사용된 몬스터를 구분합니다.
        uint version = target.SpawnVersion;
        float startTime = Time.time;
        float nextSearch = 0f;
        float nextHit = 0f;

        while (true)
        {
            float elapsed = Time.time - startTime;
            if (target != null && (!target.IsTargetable || target.SpawnVersion != version))
                target = null;

            // 대상이 없으면 마지막 위치를 유지하며 새로 소환된 적을 찾습니다.
            if (target == null && elapsed >= nextSearch)
            {
                target = FindNearestTarget();
                if (target != null)
                    version = target.SpawnVersion;

                nextSearch = elapsed + 0.1f;
            }

            if (target != null)
            {
                transform.position = Vector3.MoveTowards(transform.position,
                    target.transform.position, moveSpeed * Time.deltaTime);
            }

            // 0초부터 4.5초까지 10회. 긴 프레임에서도 지나간 타격을 빠뜨리지 않습니다.
            while (nextHit < duration && nextHit <= elapsed)
            {
                areaDamage.DamageEnemiesInRange(damage, targets);
                nextHit += hitInterval;
            }

            if (elapsed >= duration)
                break;

            yield return null;
        }

        // 지속시간이 끝나면 별도 연출 없이 바로 풀에 반환합니다.
        cooldown.Finish();
        pool.Despawn(transform);
    }

    private MonsterController FindNearestTarget()
    {
        if (!PoolManager.Pools.TryGetValue("Monster", out var monsters))
            return null;

        MonsterController nearest = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < monsters.Count; i++)
        {
            var monster = monsters[i].GetComponent<MonsterController>();
            if (monster == null || !monster.IsTargetable)
                continue;

            Vector2 offset = monster.transform.position - transform.position;
            if (offset.sqrMagnitude < bestDistance)
            {
                bestDistance = offset.sqrMagnitude;
                nearest = monster;
            }
        }
        return nearest;
    }

}
