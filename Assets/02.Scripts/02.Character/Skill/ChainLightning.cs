using System.Collections;
using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

public class ChainLightning : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    private ParticleSystem particles;
    [SerializeField] private float jumpDelay = 0.12f;
    [SerializeField, Min(0.01f)] private float arcLifetime = 0.2f;
    [SerializeField, Min(0.01f)] private float arcWidth = 0.5f;

    [Header("효과음")]
    [SerializeField] private AudioClip hitSound;                 // 번개가 적에게 닿을 때마다
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.5f;

    // UV.xy는 구간 내 위치, UV.z는 파티클의 진행률입니다.
    private static readonly List<ParticleSystemVertexStream> arcStreams = new List<ParticleSystemVertexStream>
    {
        ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
        ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent
    };
    private SpawnPool skillPool;
    private readonly List<MonsterController> hitMonsters = new List<MonsterController>(3);

    private void OnSpawned(SpawnPool pool)
    {
        particles = GetComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        // 각 구간을 월드 좌표의 독립 파티클로 남겨 다음 타격 때도 경로가 보이게 합니다.
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize3D = true;
        var emission = particles.emission;
        emission.enabled = false;
        var sheet = particles.textureSheetAnimation;
        sheet.enabled = false;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.alignment = ParticleSystemRenderSpace.World;
        renderer.sortingLayerName = "Enemy";
        renderer.sortingOrder = 100;
        renderer.SetActiveVertexStreams(arcStreams);
        particles.Play();
        skillPool = pool;
        hitMonsters.Clear();
    }

    public void Init(SkillManager skillManager, MonsterController firstTarget, double damage)
    {
        cooldown.SetCastTimeLeft(jumpDelay * 2f);
        StartCoroutine(AttackTargets(skillManager, firstTarget.transform.position, firstTarget, damage));
    }

    private IEnumerator AttackTargets(SkillManager skillManager, Vector3 start, MonsterController target, double damage)
    {
        while (target != null && hitMonsters.Count < 3)
        {
            // 타격으로 적이 회수되기 전에 도착점을 기록합니다.
            Vector3 end = target.transform.position;
            hitMonsters.Add(target);
            if (hitMonsters.Count > 1)
                ShowArc(start, end);

            // 줄기가 넘어가는 순서를 읽을 수 있게 타격점에만 작은 섬광을 남깁니다.
            ShowContact(end);

            // 전이될 때마다 한 번씩, 최대 3번 재생합니다.
            if (hitSound != null)
                SoundManager.Instance.SoundSfx(hitSound, hitVolume);

            target.AttackHit(damage);
            if (hitMonsters.Count == 3)
                break;

            yield return new WaitForSeconds(jumpDelay);
            start = end;
            target = skillManager.FindSkillTarget(hitMonsters);
        }

        // 남은 번개 잔상은 쿨타임을 지연시키지 않습니다.
        cooldown.Finish();
        if (hitMonsters.Count > 1)
            yield return new WaitForSeconds(arcLifetime);

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        skillPool.Despawn(transform);
    }

    private void ShowArc(Vector3 start, Vector3 end)
    {
        Vector2 direction = end - start;
        if (direction.sqrMagnitude < 0.000001f)
            return;

        // 월드 XY 평면에서 입자의 가로축을 실제 타격 방향에 맞춥니다.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var arc = new ParticleSystem.EmitParams
        {
            position = (start + end) * 0.5f,
            velocity = Vector3.zero,
            rotation = -angle,
            startSize3D = new Vector3(direction.magnitude, Mathf.Min(arcWidth, direction.magnitude * 0.55f), 1f),
            startLifetime = arcLifetime
        };
        particles.Emit(arc, 1);
    }

    private void ShowContact(Vector3 position)
    {
        // 알파 0.5는 같은 재질에서 원형 명중광을 선택하는 표시입니다.
        var spark = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = Vector3.zero,
            startSize3D = new Vector3(0.55f, 0.55f, 1f),
            startColor = new Color32(90, 120, 255, 128),
            startLifetime = 0.13f
        };
        particles.Emit(spark, 1);
    }
}
