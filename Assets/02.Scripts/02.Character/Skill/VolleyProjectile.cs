using System.Collections;
using PathologicalGames;
using UnityEngine;

public class VolleyProjectile : MonoBehaviour
{
    [Header("비행")]
    [SerializeField, Min(0.05f)] private float flightTime = 0.55f;

    // 값을 키우면 처음에 양옆으로 더 크게 벌어집니다.
    [SerializeField, Min(0f)] private float curveWidth = 1.5f;

    // 같은 어깨에서 출발한 세 발이 위아래로 벌어지는 간격입니다.
    [SerializeField, Min(0f)] private float laneSpacing = 0.65f;

    // 파티클 머리가 비행 방향과 어긋나면 Inspector에서 맞춥니다.
    [SerializeField] private float rotationOffset;

    [Header("효과음")]
    [SerializeField] private AudioClip shootSound;               // 6발을 발사할 때
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.5f;
    [SerializeField] private AudioClip hitSound;                 // 6발이 도착했을 때
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.5f;

    private ParticleSystem projectileEffect;
    private ParticleSystem[] particles;

    private void Awake()
    {
        projectileEffect = GetComponent<ParticleSystem>();
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    public void Fire(SpawnPool pool, MonsterController target, double damage, int side, int lane)
    {
        // 풀에서 재사용할 때 이전 발사의 입자를 지웁니다.
        projectileEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        projectileEffect.Play(true);

        if (IsSoundLeader(side, lane) && shootSound != null)
            SoundManager.Instance.SoundSfx(shootSound, shootVolume);

        StartCoroutine(Fly(pool, target, damage, side, lane));
    }

    // 6발이 같은 순간에 출발하고 도착하므로 첫 번째 탄만 소리를 냅니다.
    // 모두 재생하면 같은 소리가 6번 겹쳐 지나치게 커집니다.
    private bool IsSoundLeader(int side, int lane)
    {
        return side < 0 && lane == 0;
    }

    private IEnumerator Fly(SpawnPool pool, MonsterController target, double damage, int side, int lane)
    {
        Vector3 start = transform.position;
        Vector3 control = start + new Vector3(
            side * (curveWidth + lane * 0.25f),
            (lane - 1) * laneSpacing,
            0f);

        Vector3 destination = target.transform.position;

        for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
        {
            // 비행 중 목표가 죽으면 마지막으로 확인한 위치까지만 날아갑니다.
            if (target != null && target.IsTargetable)
                destination = target.transform.position;
            else
                target = null;

            float t = elapsed / flightTime;

            // 두 선분 위의 점을 다시 보간해서 2차 베지어 곡선을 만듭니다.
            Vector3 first = Vector3.Lerp(start, control, t);
            Vector3 second = Vector3.Lerp(control, destination, t);
            transform.position = Vector3.Lerp(first, second, t);

            Vector3 direction = second - first;
            if (direction.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
            }

            yield return null;
        }

        if (IsSoundLeader(side, lane) && hitSound != null)
            SoundManager.Instance.SoundSfx(hitSound, hitVolume);

        if (target != null && target.IsTargetable)
        {
            transform.position = target.transform.position;
            target.AttackHit(damage);
        }
        else
        {
            transform.position = destination;
        }

        // 명중하면 방출을 멈추고, 수명이 끝나도 남는 링 버퍼 입자만 즉시 제거합니다.
        projectileEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        foreach (var particle in particles)
        {
            if (particle.main.ringBufferMode != ParticleSystemRingBufferMode.Disabled)
                particle.Clear(false);
        }

        // 자식 파티클의 잔광까지 사라진 뒤 풀로 반환합니다.
        while (projectileEffect.IsAlive(true))
            yield return null;
        pool.Despawn(transform);
    }
}
