using System.Collections;
using PathologicalGames;
using UnityEngine;

[RequireComponent(typeof(AreaDamageSkill))]
public class MagicClaw : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [SerializeField] private ParticleSystem firstClaw;
    [SerializeField] private ParticleSystem secondClaw;

    private AreaDamageSkill areaDamage;

    public float LastHitDelay => Mathf.Max(firstClaw.main.startDelay.constant, secondClaw.main.startDelay.constant);

    private void Awake()
    {
        areaDamage = GetComponent<AreaDamageSkill>();
    }

    public void Init(SpawnPool pool, double damage, LayerMask targets)
    {
        // 두 번째 발톱은 첫 번째 발톱의 자식이므로 함께 재생합니다.
        firstClaw.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        firstClaw.Play(true);
        StartCoroutine(Slash(pool, damage, targets));
    }

    private IEnumerator Slash(SpawnPool pool, double damage, LayerMask targets)
    {
        // 최초 대상이 죽어도 두 발톱 모두 소환 당시의 위치에서 타격합니다.
        float first = firstClaw.main.startDelay.constant;
        float second = secondClaw.main.startDelay.constant;
        float start = Time.time;

        while (Time.time - start < Mathf.Min(first, second))
            yield return null;

        areaDamage.DamageEnemiesInRange(damage, targets);

        while (Time.time - start < Mathf.Max(first, second))
            yield return null;

        areaDamage.DamageEnemiesInRange(damage, targets);

        cooldown.Finish();
        while (firstClaw.IsAlive(true))
            yield return null;

        pool.Despawn(transform);
    }
}
