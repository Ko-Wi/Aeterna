using UnityEngine;

// 스킬마다 하나씩 관리합니다. 시전 중에는 일반 쿨타임이 아직 시작되지 않습니다.
public class SkillCooldown
{
    private readonly SkillTemplate skill;
    private int attackCount;
    private float nextCastTime;
    private float totalCooldown;
    private float castStartTime;
    private float castDuration;

    public bool IsCasting => attackCount > 0;
    public float Remaining => Mathf.Max(0f, nextCastTime - Time.time);

    public SkillCooldown(SkillTemplate data)
    {
        skill = data;
        totalCooldown = skill.InitialCooltime;
        nextCastTime = Time.time + totalCooldown;
    }

    // 최초 대기와 일반 쿨타임 모두 게이지가 가득 찬 상태에서 시작합니다.
    public float GetCooldownRatio()
    {
        if (totalCooldown <= 0f)
            return 0f;

        return Mathf.Clamp01(Remaining / totalCooldown);
    }

    public void Begin()
    {
        attackCount = 1;
        castStartTime = Time.time;
        castDuration = skill.DuringCasting;
    }

    // 공격 횟수나 이동 거리에 따라 달라지는 예상 종료 시각을 UI에만 반영합니다.
    public void SetCastTimeLeft(float seconds)
    {
        castDuration = Time.time - castStartTime + Mathf.Max(0f, seconds);
    }

    // 마지막 공격이 끝나기 전에는 게이지가 완전히 사라지지 않게 합니다.
    public float GetCastRatio()
    {
        if (!IsCasting || castDuration <= 0f)
            return 0f;

        return Mathf.Clamp(1f - (Time.time - castStartTime) / castDuration, 0.01f, 1f);
    }

    // 매직클로처럼 여러 공격이 겹치면 각각의 종료를 기다립니다.
    public void AddAttack()
    {
        attackCount++;
    }

    // 마지막 공격까지 끝났을 때 한 번만 일반 쿨타임을 시작합니다.
    public void Finish()
    {
        if (attackCount == 0)
            return;

        attackCount--;
        if (attackCount == 0)
        {
            totalCooldown = skill.Cooltime;
            nextCastTime = Time.time + totalCooldown;
        }
    }
}
