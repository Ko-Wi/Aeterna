using System.Collections.Generic;
using PathologicalGames;
using UnityEngine;

// 5등급 소환수가 공통으로 사용하는 시트 재생과 중복 타격 방지입니다.
public abstract class SummonSkill : MonoBehaviour
{
    [SerializeField] protected SpriteRenderer body;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.01f)] protected float radius = 1f;
    [SerializeField, Min(0f)] protected float damageScale = 1f;

    protected SkillManager manager;
    protected SpawnPool pool;
    protected double damage;
    protected LayerMask targets;
    protected readonly Dictionary<MonsterController, uint> struck = new Dictionary<MonsterController, uint>();
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private float start;
    private int lastFrame;

    protected void Begin(SkillManager owner, SpawnPool skillPool, double attack, LayerMask layer)
    {
        manager = owner;
        pool = skillPool;
        damage = attack;
        targets = layer;
        start = Time.time;
        lastFrame = -1;
        struck.Clear();
        body.enabled = true;
        body.flipX = false;
        body.transform.localRotation = Quaternion.identity;
        body.sprite = frames[0];
    }

    // 12 FPS의 프레임 번호와 실제 이동 시간을 분리합니다.
    // 프레임이 밀려도 중간에 지나간 타격 이벤트를 순서대로 한 번씩 처리합니다.
    protected void Update()
    {
        if (!manager || !manager.isActiveAndEnabled)
        {
            pool.Despawn(transform);
            return;
        }

        float elapsed = Time.time - start;
        int frame = Mathf.Min(Mathf.FloorToInt(elapsed * 12f), Cycles * 12 - 1);
        while (lastFrame < frame)
        {
            lastFrame++;
            int index = lastFrame % 12;
            body.sprite = frames[index];
            OnFrame(lastFrame / 12, index + 1);
        }

        Animate(elapsed);
        if (gameObject.activeSelf && elapsed >= Cycles + FadeTime)
            pool.Despawn(transform);
    }

    protected virtual int Cycles => 1;
    protected virtual float FadeTime => 0f;
    protected abstract void OnFrame(int cycle, int frame);
    protected abstract void Animate(float elapsed);

    // 같은 대상의 여러 콜라이더는 한 번만 처리하고, 다음 생애는 소환 번호로 구별합니다.
    protected bool Hit(Collider2D hit, double amount)
    {
        var monster = hit.GetComponentInParent<MonsterController>();
        if (monster == null || !monster.IsTargetable)
            return false;

        uint version = monster.SpawnVersion;
        if (struck.TryGetValue(monster, out uint previous) && previous == version)
            return false;

        struck[monster] = version;
        monster.AttackHit(amount);
        return monster.SpawnVersion == version && monster.currentHp <= 0;
    }

    protected bool HitArea(Vector2 center, float range, double amount)
    {
        struck.Clear();
        var filter = new ContactFilter2D();
        filter.SetLayerMask(targets);
        filter.useTriggers = true;
        Physics2D.OverlapCircle(center, range, filter, contacts);
        bool killed = false;
        foreach (var contact in contacts)
        {
            if (Hit(contact, amount))
                killed = true;
        }
        return killed;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
