using System.Collections;
using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

public class AreaDamageSkill : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [Header("범위 공격")]
    [SerializeField] private float attackRadius = 1.5f; // 피해 반경
    [SerializeField] private int hitCount = 3;             // 총 타격 횟수
    [SerializeField] private float hitInterval = 0.4f; // 타격 사이 간격(초)

    [Header("이펙트")]
    [SerializeField] private float effectEndDelay = 0.3f; // 마지막 타격 후 반환까지의 시간

    [Header("이동속도 감소")]
    [SerializeField, Range(0f, 100f)] private float slowPercent = 0f;

    [Header("효과음")]
    [SerializeField] private AudioClip castSound;                // 장판을 설치할 때
    [SerializeField, Range(0f, 1f)] private float castVolume = 0.5f;
    [SerializeField] private AudioClip hitSound;                 // 범위 피해를 줄 때마다
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.5f;

    private SpawnPool skillPool;
    private LayerMask targetLayer;

    // 한 번의 타격에서 같은 몬스터의 콜라이더가 여러 개 잡힐 때 사용합니다.
    private readonly HashSet<MonsterController> hitMonsters = new HashSet<MonsterController>();

    // 이 장판이 현재 감속시키고 있는 몬스터입니다. 장판이 사라질 때 해제하는 데 사용합니다.
    private readonly HashSet<MonsterController> slowedMonsters = new HashSet<MonsterController>();

    // 이 장판에 들어간 몬스터의 발밑에 표시할 이펙트입니다.
    [SerializeField] private Transform slowEffectPrefab;

    private void OnSpawned(SpawnPool pool)
    {
        skillPool = pool;
    }

    public void Init(double damagePerHit, LayerMask targetLayer)
    {
        StartCoroutine(AttackAndDespawn(damagePerHit, targetLayer, attackRadius));
    }

    // 단발 판정은 이 프리팹의 공격 반경만 사용하고 타격 시간은 각 스킬이 결정합니다.
    public void DamageEnemiesInRange(double damagePerHit, LayerMask targetLayer)
    {
        DamageEnemiesInRange(damagePerHit, targetLayer, attackRadius);
    }

    private void DamageEnemiesInRange(double damagePerHit, LayerMask targetLayer, float radius)
    {
        // 맞은 몬스터 수와 상관없이 타격 한 번에 한 번만 재생합니다.
        if (hitSound != null)
            SoundManager.Instance.SoundSfx(hitSound, hitVolume);

        // 다음 타격에서는 같은 몬스터도 다시 맞을 수 있게 기록을 비웁니다.
        hitMonsters.Clear();

        var colliders = Physics2D.OverlapCircleAll(transform.position, radius, targetLayer);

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

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (slowPercent <= 0f || !isActiveAndEnabled)
            return;

        if ((targetLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        var monster = other.GetComponentInParent<MonsterController>();

        // 몬스터가 생존 중일 때 사용하는 본체 콜라이더 하나만 진입·이탈 기준으로 삼습니다.
        if (monster == null || !monster.IsTargetable || other != monster._collider2D)
            return;

        if (slowedMonsters.Add(monster))
            monster.AddFieldSlow(this, slowPercent, slowEffectPrefab);
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        var monster = other.GetComponentInParent<MonsterController>();

        if (monster == null || other != monster._collider2D)
            return;

        // 이 장판에서 걸었던 감속만 해제합니다.
        if (slowedMonsters.Remove(monster))
            monster.RemoveFieldSlow(this);
    }
    // 몬스터가 먼저 풀로 돌아갈 때 호출합니다.
    public void ForgetMonster(MonsterController monster)
    {
        slowedMonsters.Remove(monster);
    }

    public void InitIceField(double damagePerHit, LayerMask targetLayer)
    {
        // 트리거에서 감속 대상을 확인할 때 사용하는 레이어입니다.
        this.targetLayer = targetLayer;

        var explosion = transform.Find("explosion_controller").GetComponent<ParticleSystem>();

        // 풀에서 재사용할 때 이전 폭발 파티클이 타격으로 집계되지 않도록 초기화합니다.
        explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        explosion.Play(false);

        if (castSound != null)
            SoundManager.Instance.SoundSfx(castSound, castVolume);

        StartCoroutine(IceFieldAttackRoutine(explosion, damagePerHit));
    }
    private IEnumerator IceFieldAttackRoutine(ParticleSystem explosion, double damagePerHit)
    {
        int appliedHits = 0;

        while (explosion.isPlaying && appliedHits < hitCount)
        {
            // 부모 파티클 1개 생성 = 폭발 효과 1회입니다.
            // Start Delay 동안에는 0이므로 설치 직후 피해가 들어가지 않습니다.
            int explosionCount = explosion.particleCount;

            // 한 프레임에 폭발이 두 번 잡혀도 각각 한 번씩 피해를 줍니다.
            while (appliedHits < explosionCount && appliedHits < hitCount)
            {
                DamageEnemiesInRange(damagePerHit, targetLayer, attackRadius);
                appliedHits++;
            }

            if (appliedHits < hitCount)
                yield return null;
        }

        // 마지막 폭발 이후에도 바닥 원이 보이는 동안에는 감속을 유지합니다.
        var fieldCircle = transform.Find("target_circle_out").GetComponent<ParticleSystem>();

        while (fieldCircle.IsAlive(false))
            yield return null;

        // 장판이 사라지고 감속이 끝나는 시점입니다.
        cooldown.Finish();

        // 바닥 원이 끝나면 장판을 회수합니다.
        // 기존 OnDisable()이 이 장판의 감속을 해제하고, 마지막 장판이면 눈송이도 반환합니다.
        skillPool.Despawn(transform);
    }
    // 범위 폭발(풀링 회수X)
    public IEnumerator AttackRoutine(double damagePerHit, LayerMask targetLayer, float radius, ParticleSystem hitEffect = null, SkillCooldown attackCooldown = null)
    {
        this.targetLayer = targetLayer;

        // 지면 폭발과 주사위 폭발은 마지막 타격까지만 표시합니다.
        attackCooldown?.SetCastTimeLeft((hitCount - 1) * hitInterval);
        for (int i = 0; i < hitCount; i++)
        {
            if (i > 0)
            {
                yield return new WaitForSeconds(hitInterval);

                // 첫 폭발은 오브젝트가 켜질 때 자동 재생됩니다.
                // 두 번째 타격부터는 폭발 본체와 자식 파티클을 처음부터 다시 재생합니다.
                if (hitEffect != null)
                {
                    hitEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    hitEffect.Play(true);
                }
            }

            // 폭발을 재생한 프레임에 범위 피해를 한 번 줍니다.
            DamageEnemiesInRange(damagePerHit, targetLayer, radius);
        }

        // 마지막 폭발이 보인 뒤 주사위로 돌아갑니다.
        // 지면 폭발과 주사위의 마지막 공격 직후입니다.
        attackCooldown?.Finish();

        if (effectEndDelay > 0f)
            yield return new WaitForSeconds(effectEndDelay);
    }
    // 범위 폭발(풀링 회수O)
    private IEnumerator AttackAndDespawn(double damagePerHit, LayerMask targetLayer, float radius)
    {
        yield return AttackRoutine(damagePerHit, targetLayer, radius, attackCooldown: cooldown);
        skillPool.Despawn(transform);
    }
    
    private void OnDisable()
    {
        // 장판이 먼저 사라지면 Exit 이벤트가 없어도 남아 있는 몬스터들의 감속을 해제합니다.
        foreach (var monster in slowedMonsters)
        {
            if (monster != null)
                monster.RemoveFieldSlow(this);
        }

        slowedMonsters.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = slowPercent > 0f ? Color.cyan : new Color(1f, 0.55f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, attackRadius);
    }
}
