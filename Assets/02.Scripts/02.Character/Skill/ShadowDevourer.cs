using PathologicalGames;
using UnityEngine;

public class ShadowDevourer : SummonSkill
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [SerializeField] private Vector2 mouthOffset = new Vector2(0.46f, -0.12f);
    [SerializeField] private ParticleSystem shadowPool;
    [SerializeField] private ParticleSystem biteEffect;
    [SerializeField] private ParticleSystem vanishSmoke;
    private int biteNumber;
    private MonsterController prey;
    private uint version;

    public void Cast(SkillManager owner, SpawnPool skillPool, double attack, LayerMask layer,
        MonsterController target, int number)
    {
        Begin(owner, skillPool, attack, layer);
        // 소환수 애니메이션은 초당 12프레임이며 첫 프레임부터 재생됩니다.
        cooldown.SetCastTimeLeft(7f / 12f);
        prey = target;
        version = target.SpawnVersion;
        biteNumber = number;
        body.transform.localPosition = -(Vector3)mouthOffset;
        // 풀에서 재사용할 때 이전 사냥의 잔상을 지웁니다.
        shadowPool.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        biteEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        vanishSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        shadowPool.Play(true);
    }

    protected override void OnFrame(int cycle, int frame)
    {
        if (frame == 10)
            vanishSmoke.Play(true);

        if (frame != 8)
            return;

        biteEffect.Play(true);
        // 실제 물어뜯기 한 번으로 처치한 적이 여러 마리여도 후속 소환은 하나입니다.
        bool killed = HitArea(transform.position, radius, damage * damageScale);
        if (biteNumber >= 5)
        {
            cooldown.Finish();
            return;
        }

        bool bossAlive = prey != null && prey.SpawnVersion == version &&
            prey.IsTargetable && prey._enemyCategory == EnemyCategory.Boss;
        if (bossAlive && manager.IsOnlyBoss(prey))
            manager.SpawnDevourer(prey, biteNumber + 1, damage, cooldown);
        else if (killed)
            manager.SpawnDevourer(manager.FindSkillTarget(), biteNumber + 1, damage, cooldown);
        else
            cooldown.Finish();
    }

    protected override void Animate(float elapsed)
    {
        // 입을 벌리는 동안만 먹잇감을 따라가고, 물어뜯은 뒤에는 그 자리에서 사라집니다.
        if (elapsed < 7f / 12f && prey != null && prey.IsTargetable && prey.SpawnVersion == version)
            transform.position = prey.transform.position;
    }
}
