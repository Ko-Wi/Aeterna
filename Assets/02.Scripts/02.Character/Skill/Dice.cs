using PathologicalGames;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Dice : MonoBehaviour
{
    // 풀에서 꺼낼 때 이번 시전의 상태를 전달받습니다.
    [System.NonSerialized] public SkillCooldown cooldown;

    [Header("주사위")]
    [SerializeField] private SpriteRenderer dice;
    [SerializeField] private Sprite[] faces; // Face1부터 Face6까지 순서대로 연결합니다.

    [Header("홀수 - 번개")]
    [SerializeField] private ParticleSystem lightningStrike;
    [SerializeField, Min(0.01f)] private float lightningInterval = 0.2f;

    [Header("짝수 - 지면 폭발")]
    [SerializeField] private AreaDamageSkill earthExplosion;
    [SerializeField, Min(0f)] private float explosionRadius = 2f;

    [Header("효과음")]
    [SerializeField] private AudioClip landSound;                // 주사위가 바닥에 떨어졌을 때
    [SerializeField, Range(0f, 1f)] private float landVolume = 0.5f;
    [SerializeField] private AudioClip lightningSound;           // 홀수 번개가 칠 때마다
    [SerializeField, Range(0f, 1f)] private float lightningVolume = 0.5f;
    // 짝수 폭발음은 자식인 Earth_Explosion의 효과음을 그대로 사용합니다.

    private const int LightningHitCount = 8;
    private const float LightningEffectTime = 0.8f;

    private Animator diceAnimator;

    private Vector3 diceGroundPosition;
    // 살아 있는 적을 한 번씩 맞히기 전까지 같은 적을 다시 뽑지 않도록 기록합니다.
    private readonly List<MonsterController> hitMonsters = new List<MonsterController>();

    private void Awake()
    {
        // 회전 애니메이션은 주사위 이미지와 같은 자식에 있습니다.
        diceAnimator = dice.GetComponent<Animator>();

        // 프리팹에서 맞춘 이미지 위치를 착지 기준점으로 사용합니다.
        diceGroundPosition = dice.transform.localPosition;
    }

    public void Cast(SkillManager skillManager, SpawnPool pool, double damage, LayerMask targets)
    {
        StartCoroutine(Drop(skillManager, pool, damage, targets));
    }

    private IEnumerator Drop(SkillManager skillManager, SpawnPool pool, double damage, LayerMask targets)
    {
        const float fallTime = 0.62f;
        const float fallHeight = 3.5f;

        // 풀에서 다시 꺼냈을 때 주사위를 보이게 합니다.
        dice.color = Color.white;

        // 낙하 시간에 맞춰 회전 애니메이션을 처음부터 재생합니다.
        diceAnimator.enabled = true;
        diceAnimator.speed = 1f / fallTime;
        diceAnimator.Play("Base Layer.ShowDice", 0, 0f);
        diceAnimator.Update(0f);

        // 프리팹에서 설정한 착지 위치를 기준으로 높이만 더합니다.
        for (float elapsed = 0f; elapsed < fallTime; elapsed += Time.deltaTime)
        {
            float progress = elapsed / fallTime;
            float height = fallHeight * (1f - progress * progress);

            dice.transform.localPosition = diceGroundPosition + Vector3.up * height;
            yield return null;
        }

        // 설정한 위치에 정확히 착지한 뒤, 회전을 멈추고 결과 눈을 표시합니다.
        dice.transform.localPosition = diceGroundPosition;
        diceAnimator.enabled = false;

        int result = Random.Range(1, 7);
        dice.sprite = faces[result - 1];

        // 주사위 이미지만 튀고, 스킬 효과는 착지와 동시에 시작합니다.
        StartCoroutine(BounceOnLanding());

        if (landSound != null)
            SoundManager.Instance.SoundSfx(landSound, landVolume);

        if (result % 2 == 0)
        {
            var hitEffect = earthExplosion.GetComponent<ParticleSystem>();

            // 자식을 켜면 첫 폭발이 재생됩니다.
            earthExplosion.gameObject.SetActive(true);

            // 이후에는 타격 간격에 맞춰 같은 폭발을 다시 재생합니다.
            yield return earthExplosion.AttackRoutine(damage, targets, explosionRadius, hitEffect, cooldown);

            earthExplosion.gameObject.SetActive(false);
        }
        else
        {
            // 홀수는 마지막 번개 이펙트까지 기다립니다.
            yield return StrikeRandomMonsters(skillManager, pool, damage);
        }

        // 스킬이 끝난 뒤 주사위를 서서히 투명하게 하고 풀에 반환합니다.
        const float fadeTime = 0.16f;

        for (float elapsed = 0f; elapsed < fadeTime; elapsed += Time.deltaTime)
        {
            float alpha = 1f - elapsed / fadeTime;
            dice.color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }

        dice.color = Color.clear;
        pool.Despawn(transform);
    }

    private IEnumerator StrikeRandomMonsters(SkillManager skillManager, SpawnPool pool, double damage)
    {
        hitMonsters.Clear();

        var interval = new WaitForSeconds(lightningInterval);
        float lastStrikeEndTime = 0f;
        cooldown.SetCastTimeLeft((LightningHitCount - 1) * lightningInterval);

        for (int i = 0; i < LightningHitCount; i++)
        {
            // 첫 번개는 즉시 떨어지고, 두 번째부터 Inspector에 설정한 간격을 둡니다.
            if (i > 0)
                yield return interval;

            // 타격 직전에 맵 전체에서 살아 있는 적을 고릅니다.
            var monster = skillManager.FindSkillTarget(hitMonsters);

            if (monster == null)
            {
                // 살아 있는 적을 모두 한 번씩 맞혔으면 다시 전체에서 고릅니다.
                // 보스 한 마리만 살아 있으면 같은 보스에게 계속 떨어집니다.
                hitMonsters.Clear();
                monster = skillManager.FindSkillTarget(hitMonsters);

                // 적이 전멸했어도 이미 떨어진 마지막 번개는 끝까지 보여줍니다.
                if (monster == null)
                    break;
            }

            hitMonsters.Add(monster);

            var strike = pool.Spawn(lightningStrike.transform, monster.transform.position, Quaternion.identity);
            var particles = strike.GetComponent<ParticleSystem>();

            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(true);
            pool.Despawn(strike, LightningEffectTime);

            if (lightningSound != null)
                SoundManager.Instance.SoundSfx(lightningSound, lightningVolume);

            // 마지막으로 생성한 번개가 풀에 반환될 시각입니다.
            lastStrikeEndTime = Time.time + LightningEffectTime;

            monster.AttackHit(damage);
        }

        // 타격이 끝나도 번개가 아직 보이는 동안에는 주사위 눈을 유지합니다.
        cooldown.Finish();
        while (Time.time < lastStrikeEndTime)
            yield return null;
    }

    private IEnumerator BounceOnLanding()
    {
        const float bounceTime = 0.18f;
        const float bounceHeight = 0.13f;

        for (float elapsed = 0f; elapsed < bounceTime; elapsed += Time.deltaTime)
        {
            float bounce = Mathf.Sin(Mathf.PI * elapsed / bounceTime);

            dice.transform.localPosition = diceGroundPosition + Vector3.up * (bounceHeight * bounce);
            yield return null;
        }

        // 바운스가 끝나면 프리팹에서 맞춰 둔 위치로 돌아옵니다.
        dice.transform.localPosition = diceGroundPosition;
    }

    private void OnDisable()
    {
        // 폭발 도중 주사위가 풀로 반환된 경우에도 다음 소환에서 폭발이 켜지지 않게 합니다.
        earthExplosion.gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        // 실제 피해 판정과 같은 중심, 같은 반경으로 짝수 폭발 범위를 표시합니다.
        if (earthExplosion == null)
            return;

        Gizmos.color = new Color(1f, 0.55f, 0.1f);
        Gizmos.DrawWireSphere(earthExplosion.transform.position, explosionRadius);
    }
}
