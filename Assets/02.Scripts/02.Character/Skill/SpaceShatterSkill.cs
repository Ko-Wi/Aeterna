using PathologicalGames;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpaceShatterSkill : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [Header("공간 파쇄")]
    [SerializeField, Min(0f)] private float hitRadius = 1.5f;

    // 파티클 재생 후 중앙이 번쩍이는 시점입니다.
    [SerializeField, Min(0f)] private float flashTime = 0.14f;

    [Header("효과음")]
    [SerializeField] private AudioClip castSound;                // 공간에 금이 갈 때
    [SerializeField, Range(0f, 1f)] private float castVolume = 0.5f;
    [SerializeField] private AudioClip hitSound;                 // 섬광과 함께 깨질 때
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.5f;

    public float HitRadius => hitRadius;

    private ParticleSystem fracture;
    private readonly HashSet<MonsterController> hitMonsters = new HashSet<MonsterController>();

    private void Awake()
    {
        fracture = GetComponent<ParticleSystem>();
    }

    public void Cast(SpawnPool pool, double damage, LayerMask targetLayer)
    {
        // 풀에서 다시 사용해도 균열과 파편이 첫 프레임부터 재생되게 합니다.
        fracture.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fracture.Play(true);

        if (castSound != null)
            SoundManager.Instance.SoundSfx(castSound, castVolume);

        cooldown.SetCastTimeLeft(flashTime);
        StartCoroutine(ShatterRoutine(pool, damage, targetLayer));
    }

    private IEnumerator ShatterRoutine(SpawnPool pool, double damage, LayerMask targetLayer)
    {
        // 파티클의 재생 시간을 기준으로 섬광과 피해 타이밍을 맞춥니다.
        while (fracture.time < flashTime && fracture.isPlaying)
            yield return null;

        if (hitSound != null)
            SoundManager.Instance.SoundSfx(hitSound, hitVolume);

        AttackOnce(damage, targetLayer);
        cooldown.Finish();

        // 전경 파편까지 모두 사라진 뒤 풀에 반환합니다.
        while (fracture.IsAlive(true))
            yield return null;

        pool.Despawn(transform);
    }

    private void AttackOnce(double damage, LayerMask targetLayer)
    {
        hitMonsters.Clear();

        var hits = Physics2D.OverlapCircleAll(transform.position, hitRadius, targetLayer);

        foreach (var hit in hits)
        {
            var monster = hit.GetComponentInParent<MonsterController>();

            if (monster != null && monster.IsTargetable && hitMonsters.Add(monster))
                monster.AttackHit(damage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.75f, 0.45f, 1f);
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}
