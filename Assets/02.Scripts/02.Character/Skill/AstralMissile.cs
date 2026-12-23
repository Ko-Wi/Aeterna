using PathologicalGames;
using UnityEngine;

public class AstralMissile : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speed = 9f;
    private Transform body;
    private MeshRenderer tip;
    private SpriteRenderer glow;
    private TrailRenderer trail;
    private ParticleSystem flash;
    private SkillManager manager;
    private SpawnPool pool;
    private MonsterController target;
    private uint version;
    private double damage;
    private Vector3 origin, control;
    private float elapsed, duration;

    private void Awake()
    {
        body = transform.Find("Body");
        tip = body.GetComponentInChildren<MeshRenderer>();
        glow = body.GetComponentInChildren<SpriteRenderer>();
        trail = GetComponentInChildren<TrailRenderer>();
        flash = GetComponentInChildren<ParticleSystem>();
    }

    public void Fire(SkillManager owner, SpawnPool skillPool, MonsterController enemy, double amount)
    {
        manager = owner;
        pool = skillPool;
        damage = amount;
        body.gameObject.SetActive(true);
        flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Color color = new Color(0.12f, 0.62f, 1f);
        glow.color = color;
        trail.Clear();
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);
        trail.emitting = true;
        var main = flash.main;
        main.startColor = Color.Lerp(color, Color.white, 0.48f);
        Aim(enemy);
    }

    // 목표를 향해 휘어지는 2차 베지어 곡선의 제어점입니다.
    private void Aim(MonsterController enemy)
    {
        target = enemy;
        version = enemy.SpawnVersion;
        origin = transform.position;
        Vector3 delta = enemy.transform.position - origin;
        delta.z = 0;
        control = origin + delta * 0.32f + new Vector3(-delta.y, delta.x, 0).normalized * 0.82f;
        duration = Mathf.Clamp(delta.magnitude / speed, 0.22f, 0.65f);
        elapsed = 0;
        Face(control - origin);
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.000001f)
            tip.transform.rotation = Quaternion.LookRotation(direction, Vector3.back);
    }

    private void Update()
    {
        if (!manager || !SpawnManager.Instance)
        {
            pool.Despawn(transform);
            return;
        }
        if (!body.gameObject.activeSelf)
        {
            if (!flash.IsAlive()) pool.Despawn(transform);
            return;
        }

        // 풀에서 다시 태어난 몬스터는 이전 표적으로 취급하지 않습니다.
        if (!target || !target.IsTargetable || version != target.SpawnVersion)
        {
            var replacement = manager.FindSkillTarget();
            if (!replacement)
            {
                pool.Despawn(transform);
                return;
            }
            Aim(replacement);
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        Vector3 point = Vector3.Lerp(Vector3.Lerp(origin, control, t),
            Vector3.Lerp(control, target.transform.position, t), t);
        Face(point - transform.position);
        transform.position = point;
        if (t < 1f) return;

        // 적중한 한 발은 섬광만 남기고 추가 판정을 하지 않습니다.
        body.gameObject.SetActive(false);
        trail.emitting = false;
        trail.Clear();
        flash.Play();
        target.AttackHit(damage);
    }
}
