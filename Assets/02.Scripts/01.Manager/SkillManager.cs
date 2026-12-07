using PathologicalGames;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    private MyObject myChar;
    private SpawnPool skillPool;

    [Header("스킬 설정")]
    [SerializeField] private Transform castPoint;     // 에너지 볼트가 발사되는 위치
    [SerializeField] private LayerMask monsterLayer;  // 연쇄 번개와 지진이 주변 적을 찾을 때 사용

    [Header("스킬 프리팹")]
    [SerializeField] private ProjectileController waterBoltPrefab;
    [SerializeField] private ChainLightning chainLightningPrefab;
    [SerializeField] private AreaDamageSkill earthExplosionPrefab;

    [SerializeField] private float skillRange = 4f;    // 플레이어 주변에서 첫 대상을 찾는 거리
    [SerializeField] private LayerMask targetLayer;    // 현재는 몬스터 레이어를 선택합니다.

    private readonly List<MonsterController> targetCandidates = new List<MonsterController>();


    private void Awake()
    {
        myChar = MyObject.MyChar;

        // 스킬 풀이 이미 있으면 가져오고, 처음이면 생성합니다.
        if (PoolManager.Pools.ContainsKey("SkillPool"))
            skillPool = PoolManager.Pools["SkillPool"];
        else
            skillPool = PoolManager.Pools.Create("SkillPool");
    }
    private void Update()
    {
        if (Input.GetKeyUp(KeyCode.C))
        {
            ChainLightning();
        }
        if (Input.GetKeyUp(KeyCode.W))
        {
            WaterBolt();
        }
        if (Input.GetKeyUp(KeyCode.E))
        {
            EarthExplosion();
        }
    }

    // 발사 위치 주변에서 공격 가능한 몬스터 한 마리를 무작위로 선택합니다.
    public MonsterController FindSkillTarget(List<MonsterController> hitMonsters = null)
    {
        targetCandidates.Clear();

        if (hitMonsters == null)
        {
            // 첫 타격은 발사 위치 주변의 몬스터만 추첨합니다.
            var hits = Physics2D.OverlapCircleAll(castPoint.position, skillRange, targetLayer);
            foreach (var hit in hits)
            {
                var monster = hit.GetComponentInParent<MonsterController>();
                if (monster != null && monster.IsTargetable && !targetCandidates.Contains(monster))
                    targetCandidates.Add(monster);
            }
        }
        else if (PoolManager.Pools.TryGetValue("Monster", out var monsters))
        {
            // 전이는 소환된 몬스터 전체에서 이번 시전에 맞은 대상을 제외합니다.
            for (int i = 0; i < monsters.Count; i++)
            {
                var monster = monsters[i].GetComponent<MonsterController>();
                if (monster != null && monster.IsTargetable && !hitMonsters.Contains(monster))
                    targetCandidates.Add(monster);
            }
        }

        if (targetCandidates.Count == 0)
            return null;

        int index = UnityEngine.Random.Range(0, targetCandidates.Count);
        return targetCandidates[index];
    }

    //워터볼
    public void WaterBolt()
    {
        StartCoroutine(FireWaterBolts());
    }

    // 체인라이트닝
    public void ChainLightning()
    {
        var target = FindSkillTarget();
        if (target == null) return;

        var lightning = skillPool.Spawn(chainLightningPrefab.transform, target.transform.position, Quaternion.identity);

        lightning.GetComponent<ChainLightning>().Init(this, target, myChar.TotalAttack);
    }

    // 지면폭발
    public void EarthExplosion()
    {
        var target = FindSkillTarget();
        if (target == null)
            return;

        var earthExplosion = skillPool.Spawn(earthExplosionPrefab.transform, target.transform.position, earthExplosionPrefab.transform.rotation);

        earthExplosion.GetComponent<AreaDamageSkill>().Init(myChar.TotalAttack, targetLayer);
    }

    private IEnumerator FireWaterBolts()
    {
        const int shotCount = 3;
        var interval = new WaitForSeconds(0.15f);
        double damage = myChar.TotalAttack;

        for (int i = 0; i < shotCount; i++)
        {
            // 첫 발은 즉시 발사하고, 두 번째 발부터 발사 간격만큼 기다립니다.
            if (i > 0)
                yield return interval;

            // 발사할 때마다 현재 범위 안의 몬스터 중 한 마리를 랜덤으로 선택합니다.
            var target = FindSkillTarget();
            if (target == null)
                yield break;

            var bolt = skillPool.Spawn(waterBoltPrefab.transform, castPoint.position, Quaternion.identity);
            bolt.GetComponent<ProjectileController>().Init(target, 100);
        }
    }

    // 씬에서 SkillManager를 선택하면 첫 대상을 찾는 범위를 표시합니다.
    private void OnDrawGizmosSelected()
    {
        if (castPoint == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(castPoint.position, skillRange);
    }
}
