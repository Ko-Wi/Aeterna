using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

public class ThunderPhoenix : SummonSkill
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [SerializeField] private TrailRenderer lightning;
    [SerializeField] private ParticleSystem explosion;
    [SerializeField] private ParticleSystem dashEffects;
    [SerializeField] private float explosionRadius = 1f;
    [SerializeField] private float passDistance = 1f;

    [Header("효과음")]
    [SerializeField] private AudioClip dashSound;                   // 돌진할 때마다(3번)
    [SerializeField, Range(0f, 1f)] private float dashVolume = 0.5f;
    [SerializeField] private AudioClip explosionSound;              // 마지막에 폭발할 때
    [SerializeField, Range(0f, 1f)] private float explosionVolume = 0.5f;

    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private Vector3 from;
    private Vector3 goal;
    private Vector3 end;
    private bool rushing;
    // 몬스터가 없을 때 허공으로 돌진하는 최소 거리입니다.
    private const float MinEmptyDash = 2f;
    protected override int Cycles => 3;
    protected override float FadeTime => 0.35f;

    public void Cast(SkillManager owner, SpawnPool skillPool, double attack, LayerMask layer)
    {
        Begin(owner, skillPool, attack, layer);
        // 소환수 애니메이션은 초당 12프레임이며 첫 프레임부터 재생됩니다.
        cooldown.SetCastTimeLeft(35f / 12f);
        lightning.emitting = false;
        lightning.Clear();
        explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        dashEffects.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        rushing = false;
        from = goal = end = transform.position;
    }

    protected override void OnFrame(int cycle, int frame)
    {
        if (frame == 1 || frame == 5)
        {
            // 날개를 접는 순간 최신 위치로 직선을 확정합니다.
            var candidates = manager.GetSummonTargets();
            if (candidates.Count > 0)
                Aim(candidates);
            else if (frame == 1)
                AimBack();   // 몬스터가 없어도 사라지지 않고 다음 돌진까지 살아남습니다.
            // 5프레임에 몬스터가 없으면 1프레임에 정한 방향 그대로 허공을 가릅니다.

            if (frame == 1)
                return;
            struck.Clear();
            rushing = true;
            lightning.emitting = true;
            // 돌진 중에만 경로를 따라 전기와 깃털을 남깁니다.
            dashEffects.Play(true);
            if (dashSound != null)
                SoundManager.Instance.SoundSfx(dashSound, dashVolume);
        }
        else if (frame == 10)
        {
            Sweep(end);
            rushing = false;
            lightning.emitting = false;
            dashEffects.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        else if (cycle == 2 && frame == 12)
        {
            // 피닉스가 빠져나간 끝점이 아니라 마지막 적을 통과한 지점에서 폭발합니다.
            explosion.transform.position = goal;
            explosion.Play(true);
            if (explosionSound != null)
                SoundManager.Instance.SoundSfx(explosionSound, explosionVolume);
            HitArea(goal, explosionRadius, damage * damageScale);
            cooldown.Finish();
        }
    }

    private void Aim(IReadOnlyList<MonsterController> candidates)
    {
        from = transform.position;
        int best = -1;
        float bestLength = 0f;

        // 후보마다 직선에 투영하여 관통할 수 있는 적 수와 가장 먼 교차점을 구합니다.
        foreach (var target in candidates)
        {
            Vector2 delta = target.transform.position - from;
            Vector2 direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
            float length = 0f;
            int count = 0;

            foreach (var monster in candidates)
            {
                Vector2 offset = monster.transform.position - from;
                float projection = Vector2.Dot(direction, offset);
                if (projection < 0f || offset.sqrMagnitude - projection * projection > radius * radius)
                    continue;

                length = Mathf.Max(length, projection);
                count++;
            }

            if (count < best || (count == best && length <= bestLength))
                continue;

            best = count;
            bestLength = length;
            goal = from + (Vector3)direction * length;
            end = goal + (Vector3)direction * passDistance;
            Face(direction);
        }
    }

    // 노릴 몬스터가 없으면 방금 날아온 길을 되돌아갑니다. 화면 밖으로 계속 멀어지지 않습니다.
    private void AimBack()
    {
        Vector2 delta = from - transform.position;
        Vector2 direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
        from = transform.position;

        // 마지막 돌진이었다면 도착한 자리에서 폭발합니다.
        goal = end = from + (Vector3)direction * Mathf.Max(delta.magnitude, MinEmptyDash);
        Face(direction);
    }

    // 날아가는 방향으로 몸을 돌립니다.
    private void Face(Vector2 direction)
    {
        body.flipX = direction.x < 0f;
        Vector2 facing = body.flipX ? -direction : direction;
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        body.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Sweep(Vector3 destination)
    {
        // 두 프레임 사이에 통과한 몬스터도 놓치지 않도록 구간 전체를 검사합니다.
        Vector2 delta = destination - transform.position;
        if (delta.sqrMagnitude <= 0f)
            return;

        var filter = new ContactFilter2D();
        filter.SetLayerMask(targets);
        filter.useTriggers = true;
        Physics2D.CircleCast(transform.position, radius, delta.normalized, filter, hits, delta.magnitude);
        foreach (var hit in hits)
            Hit(hit.collider, damage * damageScale);

        transform.position = destination;
    }

    protected override void Animate(float elapsed)
    {
        if (rushing)
        {
            float progress = (Mathf.Repeat(elapsed, 1f) * 12f - 4f) / 5f;
            Sweep(Vector3.Lerp(from, end, progress));
        }
        body.enabled = elapsed < 3f;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Application.isPlaying ? goal : transform.position, explosionRadius);
    }
}
