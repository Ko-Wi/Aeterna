using System.Collections;
using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

public class AreaDamageSkill : MonoBehaviour
{
    [Header("범위 공격")]
    [SerializeField] private float attackRadius = 1.5f; // 피해 반경
    [SerializeField] private int hitCount = 3;             // 총 타격 횟수
    [SerializeField] private float hitInterval = 0.4f; // 타격 사이 간격(초)

    [Header("이펙트")]
    [SerializeField] private float effectEndDelay = 0.3f; // 마지막 타격 후 반환까지의 시간

    private SpawnPool skillPool;

    // 한 번의 타격에서 같은 몬스터의 콜라이더가 여러 개 잡힐 때 사용합니다.
    private readonly HashSet<MonsterController> hitMonsters = new HashSet<MonsterController>();

    private void OnSpawned(SpawnPool pool)
    {
        skillPool = pool;
    }

    // damagePerHit은 한 번 타격할 때 적 한 마리에게 주는 피해입니다.
    public void Init(double damagePerHit, LayerMask targetLayer)
    {
        StartCoroutine(AttackRoutine(damagePerHit, targetLayer));
    }

    private IEnumerator AttackRoutine(double damagePerHit, LayerMask targetLayer)
    {
        for (int i = 0; i < hitCount; i++)
        {
            // 첫 타격은 즉시 실행하고, 두 번째 타격부터 간격을 둡니다.
            if (i > 0)
                yield return new WaitForSeconds(hitInterval);

            DamageEnemiesInRange(damagePerHit, targetLayer);
        }

        // 마지막 타격의 이펙트가 보인 뒤 스킬 오브젝트를 풀에 반환합니다.
        if (effectEndDelay > 0f)
            yield return new WaitForSeconds(effectEndDelay);

        skillPool.Despawn(transform);
    }

    private void DamageEnemiesInRange(double damagePerHit, LayerMask targetLayer)
    {
        // 다음 타격에서는 같은 몬스터도 다시 맞을 수 있게 기록을 비웁니다.
        hitMonsters.Clear();

        var colliders = Physics2D.OverlapCircleAll(
            transform.position, attackRadius, targetLayer);

        foreach (var hit in colliders)
        {
            var monster = hit.GetComponentInParent<MonsterController>();

            if (monster == null || !monster.IsTargetable)
                continue;

            // 한 몬스터는 이번 타격에서 한 번만 피해를 받습니다.
            if (hitMonsters.Add(monster))
                monster.AttackHit(damagePerHit);
        }
    }

    // 씬이나 프리팹 모드에서 스킬을 선택하면 실제 타격 범위를 표시합니다.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.55f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, attackRadius);
    }
}
