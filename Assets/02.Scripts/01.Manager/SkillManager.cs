using PathologicalGames;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    [Header("스킬 설정")]
    [SerializeField] private Transform castPoint;     // 스킬 발사 위치
    [SerializeField] private float skillRange = 4f;   // 첫 대상을 찾는 범위
    [SerializeField] private LayerMask targetLayer;   // 공격 대상 레이어

    [Header("1등급")]
    [SerializeField] private ProjectileController waterBoltPrefab;
    [SerializeField] private ChainLightning chainLightningPrefab;
    [SerializeField] private AreaDamageSkill earthExplosionPrefab;

    [Header("2등급")]
    [SerializeField] private AreaDamageSkill iceFieldPrefab;
    [SerializeField] private FallingStar fallingStarPrefab;
    [SerializeField] private GameObject magicPotionEffect;

    [Header("3등급")]
    [SerializeField] private Dice fallingDicePrefab;
    [SerializeField] private SpaceShatterSkill spaceShatterPrefab;
    [SerializeField] private VolleyProjectile volleyProjectilePrefab;

    [Header("4등급")]
    [SerializeField] private Inferno infernoPrefab;
    [SerializeField] private MagicClaw magicClawPrefab;
    [SerializeField] private ParticleSystem magicOverdriveStart;
    [SerializeField] private GameObject magicOverdriveEffect;

    [Header("5등급")]
    [SerializeField] private FireWhale fireWhalePrefab;
    [SerializeField] private ArcaneBuster arcaneOrbPrefab;
    [SerializeField] private ShadowDevourer shadowDevourerPrefab;

    [Header("6등급")]
    [SerializeField] private ThunderPhoenix thunderPhoenixPrefab;
    [SerializeField] private AstralBit astralBitPrefab;
    [UnityEngine.Serialization.FormerlySerializedAs("eclipsePrefab")]
    [SerializeField] private EclipseSkill eclipseEffect;

    // 스킬마다 시전 상태와 쿨타임을 따로 관리합니다.
    private SkillCooldown[] cooldowns;
    private MyObject myChar;
    private SpawnPool skillPool;
    private readonly List<MonsterController> targetCandidates = new List<MonsterController>();

    private AstralBit bit;
    private readonly List<Transform> areaSkills = new List<Transform>();

    [Header("스킬 일괄 종료")]
    [Tooltip("체크하면 모든 스킬을 한 번 종료한 뒤 자동으로 해제됩니다.")]
    public bool resetAllSkills;

    [Header("스킬 테스트")]
    [Tooltip("켜면 모든 스킬을 1레벨로 시작하고, 키를 누를 때마다 쿨타임 없이 사용합니다. 에디터에서만 동작합니다.")]
    [SerializeField] private bool skillTestMode = true;

    // 체크를 켠 채로 빌드해도 실제 게임에는 적용되지 않습니다.
    private bool IsSkillTest => skillTestMode && Application.isEditor;

    #region 스킬 공통 관리

    private void Awake()
    {
        myChar = MyObject.MyChar;

        // CSV에 등록된 스킬 수만큼 시전 상태와 쿨타임을 관리합니다.
        cooldowns = new SkillCooldown[myChar.SkillDataMgr.GetCount()];

        // 스킬 풀이 이미 있으면 가져오고, 처음이면 생성합니다.
        if (PoolManager.Pools.ContainsKey("Skill"))
            skillPool = PoolManager.Pools["Skill"];
        else
            skillPool = PoolManager.Pools.Create("SkillPool");
    }

    private void Start()
    {
        if (!IsSkillTest)
            return;

        // 테스트 중에는 아직 없는 스킬을 모두 1레벨로 얻고 시작합니다.
        for (int i = 0; i < myChar.SkillLevels.Length; i++)
        {
            if (myChar.SkillLevels[i] <= 0)
                myChar.AddSkill((SkillType)i);
        }
    }

    private void OnEnable()
    {
        ResetSkillCooldowns();
    }
    private void OnDisable()
    {
        ResetAllSkills();
    }
    private void Update()
    {
        if (resetAllSkills)
        {
            ResetAllSkills();
            return;
        }

        // 마력 포션 이펙트
        if (magicPotionEffect != null && magicPotionEffect.activeSelf != myChar.IsMagicPotionActive)
            magicPotionEffect.SetActive(myChar.IsMagicPotionActive);

        // 마력 폭주 이펙트
        if (magicOverdriveEffect != null && magicOverdriveEffect.activeSelf != myChar.IsMagicOverdriveActive)
            magicOverdriveEffect.SetActive(myChar.IsMagicOverdriveActive);

        // 캐릭터 버프가 실제로 해제되면 쿨타임을 시작합니다.
        if (IsCasting(SkillType.MagicPotion) && !myChar.IsMagicPotionActive)
            cooldowns[(int)SkillType.MagicPotion].Finish();
        if (IsCasting(SkillType.MagicOverdrive) && !myChar.IsMagicOverdriveActive)
            cooldowns[(int)SkillType.MagicOverdrive].Finish();
        if (IsCasting(SkillType.Eclipse) && (!eclipseEffect || !eclipseEffect.IsActive))
            cooldowns[(int)SkillType.Eclipse].Finish();

        // 장착된 스킬 자동 사용
        AutoCastSkills();

        if (Input.GetKeyUp(KeyCode.C)) ChainLightning();
        if (Input.GetKeyUp(KeyCode.W)) WaterBolt();
        if (Input.GetKeyUp(KeyCode.E)) EarthExplosion();
        if (Input.GetKeyDown(KeyCode.Alpha1)) CastIceField();
        if (Input.GetKeyDown(KeyCode.Alpha2)) Starfall();
        if (Input.GetKeyDown(KeyCode.Alpha3)) MagicPotion();
        if (Input.GetKeyDown(KeyCode.Alpha4)) CastDice();
        if (Input.GetKeyDown(KeyCode.Alpha5)) CastSpaceShatter();
        if (Input.GetKeyDown(KeyCode.Alpha6)) CastCrystalVolley();
        if (Input.GetKeyDown(KeyCode.Alpha7)) CastInferno();
        if (Input.GetKeyDown(KeyCode.Alpha8)) CastMagicClaw();
        if (Input.GetKeyDown(KeyCode.Alpha9)) MagicOverdrive();
        if (Input.GetKeyDown(KeyCode.F)) CastFireWhale();
        if (Input.GetKeyDown(KeyCode.G)) CastThunderPhoenix();
        if (Input.GetKeyDown(KeyCode.H)) CastShadowDevourer();
        if (Input.GetKeyDown(KeyCode.J)) CastArcaneBuster();
        if (Input.GetKeyDown(KeyCode.K)) CastAstralBit();
        if (Input.GetKeyDown(KeyCode.L)) CastEclipse();
    }

    // 장착된 스킬을 확인하고 자동으로 사용합니다.
    private void AutoCastSkills()
    {
        for (int i = 0; i < myChar.SkillSet.Length; i++)
        {
            SkillType skillType = myChar.SkillSet[i];

            // 비어 있는 슬롯은 제외합니다.
            if (skillType == SkillType.None)
                continue;

            // 쿨타임이 남아 있는 스킬은 제외합니다.
            if (IsCasting(skillType) || GetRemainingCooldown(skillType) > 0f)
                continue;

            UseSkill(skillType);
        }
    }

    // 스킬 종류에 맞는 시전 함수를 실행합니다.
    private void UseSkill(SkillType skillType)
    {
        switch (skillType)
        {
            // 1등급
            case SkillType.WaterBolt:
                WaterBolt();
                break;

            case SkillType.EarthExplosion:
                EarthExplosion();
                break;

            case SkillType.ChainLightning:
                ChainLightning();
                break;

            // 2등급
            case SkillType.Starfall:
                Starfall();
                break;

            case SkillType.IceField:
                CastIceField();
                break;

            case SkillType.MagicPotion:
                MagicPotion();
                break;

            // 3등급
            case SkillType.Dice:
                CastDice();
                break;

            case SkillType.SpaceShatter:
                CastSpaceShatter();
                break;

            case SkillType.CrystalVolley:
                CastCrystalVolley();
                break;

            // 4등급
            case SkillType.Inferno:
                CastInferno();
                break;

            case SkillType.MagicClaw:
                CastMagicClaw();
                break;

            case SkillType.MagicOverdrive:
                MagicOverdrive();
                break;

            // 5등급
            case SkillType.FireWhale:
                CastFireWhale();
                break;

            case SkillType.ShadowDevourer:
                CastShadowDevourer();
                break;

            case SkillType.ArcaneBuster:
                CastArcaneBuster();
                break;

            // 6등급
            case SkillType.ThunderPhoenix:
                CastThunderPhoenix();
                break;

            case SkillType.Eclipse:
                CastEclipse();
                break;

            case SkillType.AstralBit:
                CastAstralBit();
                break;
        }
    }

    // 선택한 슬롯에 스킬을 장착합니다. None을 넘기면 해제합니다.
    public void EquipSkill(int slotIndex, SkillType skillType)
    {
        // 같은 스킬을 다시 선택해도 대기시간을 초기화하지 않습니다.
        if (myChar.SkillSet[slotIndex] == skillType)
            return;

        // 다른 슬롯에 장착된 스킬은 중복 장착할 수 없습니다.
        if (skillType != SkillType.None &&
            System.Array.IndexOf(myChar.SkillSet, skillType) >= 0)
            return;

        myChar.SkillSet[slotIndex] = skillType;
        SetInitialCooldown(skillType);
    }

    // 새로 장착한 스킬에만 최초 대기시간을 적용합니다.
    private void SetInitialCooldown(SkillType skillType)
    {
        if (skillType == SkillType.None)
            return;

        int index = (int)skillType;
        var skill = myChar.SkillDataMgr.GetTemplate(index);
        // 교체 전 공격이 늦게 끝나도 새 대기시간을 덮어쓰지 않게 합니다.
        cooldowns[index] = new SkillCooldown(skill);
    }

    private void ResetSkillCooldowns()
    {
        // 기존 상태와 분리합니다. 장착하지 않은 스킬도 테스트 호출이 가능합니다.
        foreach (var skill in myChar.SkillDataMgr.GetTList())
            cooldowns[skill.Index] = new SkillCooldown(skill);
    }

    public bool IsCasting(SkillType type)
    {
        return type != SkillType.None && cooldowns[(int)type].IsCasting;
    }

    // 시전 중에는 0입니다. UI에서 시전 여부는 IsCasting으로 확인합니다.
    public float GetRemainingCooldown(SkillType type)
    {
        return type == SkillType.None ? 0f : cooldowns[(int)type].Remaining;
    }

    // 장착 슬롯에 표시할 남은 쿨타임 비율입니다.
    public float GetCooldownRatio(SkillType type)
    {
        return type == SkillType.None ? 0f : cooldowns[(int)type].GetCooldownRatio();
    }

    // 시전 중에는 남은 효과 시간만 표시하고 실제 종료는 각 스킬의 Finish에서 결정합니다.
    public float GetCastRatio(SkillType type)
    {
        return type == SkillType.None ? 0f : cooldowns[(int)type].GetCastRatio();
    }

    private bool TryStartSkill(SkillType type, out SkillCooldown cooldown)
    {
        int index = (int)type;
        cooldown = cooldowns[index];

        // 테스트 중에는 시전 상태를 새로 만들어, 이전 시전이나 쿨타임이 남아 있어도 바로 사용합니다.
        // 장착한 스킬의 자동 사용은 AutoCastSkills에서 먼저 걸러지므로 원래 쿨타임을 지킵니다.
        if (IsSkillTest)
        {
            cooldown = new SkillCooldown(myChar.SkillDataMgr.GetTemplate(index));
        }
        else if (cooldown.IsCasting || cooldown.Remaining > 0f)
        {
            return false;
        }

        if (myChar.SkillLevels[index] <= 0)
            return false;

        CollectTargetsInRange();
        if (targetCandidates.Count == 0)
            return false;

        // 발동 시에는 중복 시전만 막고 쿨타임은 종료 시점에 계산합니다.
        cooldowns[index] = cooldown;
        cooldown.Begin();
        return true;
    }

    // 공격 스킬은 레벨별 계수를 공격력에 곱하고, 버프는 표의 수치를 그대로 사용합니다.
    public double GetSkillDamage(SkillType type)
    {
        int index = (int)type;
        var skill = myChar.SkillDataMgr.GetTemplate(index);
        double percent = skill.GetSkillValue(myChar.SkillLevels[index]);
        return myChar.GetCombatAttack() * percent / 100d;
    }

    // 스킬 설명에 표시할 화염고래의 내려찍기 피해 배율입니다.
    public float FireWhaleLandingScale => fireWhalePrefab.LandingScale;


    // 맵 전환 시 호출합니다. 다음 전투의 최초 대기시간을 다시 적용합니다.
    public void ResetAllSkills()
    {
        resetAllSkills = false;
        if (myChar) ResetSkillCooldowns();

        // 아직 발사되지 않은 워터볼, 별똥별, 매직 클로도 중단합니다.
        StopAllCoroutines();
        targetCandidates.Clear();
        bit = null;

        // 캐릭터 자식으로 켜진 버프는 효과와 피해 보너스를 함께 해제합니다.
        if (myChar) myChar.ClearSkillBuffs();
        if (magicPotionEffect) magicPotionEffect.SetActive(false);
        if (magicOverdriveStart)
        {
            magicOverdriveStart.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            magicOverdriveStart.gameObject.SetActive(false);
        }
        if (magicOverdriveEffect) magicOverdriveEffect.SetActive(false);
        if (eclipseEffect) eclipseEffect.gameObject.SetActive(false);

        if (!skillPool || !skillPool.isActiveAndEnabled || skillPool.Count == 0)
            return;

        // 장판과 마력구는 OnDisable에서 슬로우 이펙트와 분열탄을 직접 반환합니다.
        // 먼저 본체를 회수해야 DespawnAll에서 같은 오브젝트를 두 번 반환하지 않습니다.
        for (int i = 0; i < skillPool.Count; i++)
        {
            var item = skillPool[i];
            if (item.TryGetComponent<AreaDamageSkill>(out _) || item.TryGetComponent<ArcaneBuster>(out _))
                areaSkills.Add(item);
        }

        foreach (var item in areaSkills)
            skillPool.Despawn(item);

        areaSkills.Clear();
        skillPool.DespawnAll();
    }

    

    

    #endregion

    #region 대상 탐색

    // 시전 범위 안의 살아 있는 몬스터를 기존 targetCandidates에 담습니다.
    private void CollectTargetsInRange()
    {
        targetCandidates.Clear();

        // 첫 타격은 발사 위치 주변의 몬스터만 추첨합니다.
        var hits = Physics2D.OverlapCircleAll(castPoint.position, skillRange, targetLayer);

        foreach (var hit in hits)
        {
            var monster = hit.GetComponentInParent<MonsterController>();

            // 한 몬스터에 콜라이더가 여러 개 있어도 목록에는 한 번만 넣습니다.
            if (monster != null && monster.IsTargetable && !targetCandidates.Contains(monster))
                targetCandidates.Add(monster);
        }
    }

    // 발사 위치 주변에서 공격 가능한 몬스터 한 마리를 무작위로 선택합니다.
    public MonsterController FindSkillTarget(List<MonsterController> hitMonsters = null)
    {
        if (hitMonsters == null)
        {
            // 일반 스킬은 시전 범위 안에서 무작위 대상 한 마리를 고릅니다.
            CollectTargetsInRange();
        }
        else
        {
            // 체인라이트닝 전이와 주사위 번개는 소환된 몬스터 전체를 확인합니다.
            // 빈 목록을 전달해도 거리 제한 없이 첫 대상을 고릅니다.
            targetCandidates.Clear();

            if (PoolManager.Pools.TryGetValue("Monster", out var monsters))
            {
                for (int i = 0; i < monsters.Count; i++)
                {
                    var monster = monsters[i].GetComponent<MonsterController>();

                    if (monster != null && monster.IsTargetable && !hitMonsters.Contains(monster))
                        targetCandidates.Add(monster);
                }
            }
        }

        if (targetCandidates.Count == 0)
            return null;

        return PickRandomTarget();
    }

    // 시전 조건을 검사할 때 모은 대상 목록을 첫 타격에도 사용합니다.
    private MonsterController PickRandomTarget()
    {
        int index = Random.Range(0, targetCandidates.Count);
        return targetCandidates[index];
    }

    // 기존 후보 목록은 다음 검색 때 바뀌므로 현재 판정에서만 읽습니다.
    public IReadOnlyList<MonsterController> GetSummonTargets()
    {
        CollectTargetsInRange();
        return targetCandidates;
    }

    // 반경 안에 적이 가장 많은 대상을 고릅니다. 고래의 낙하 지점만 첫 범위 밖을 우선합니다.
    private MonsterController FindDenseTarget(float radius, Vector3 origin = default, bool preferOutside = false)
    {
        MonsterController selected = null;
        float limit = radius * radius;
        int best = -1;
        bool outsideFound = false;
        foreach (var candidate in targetCandidates)
        {
            Vector3 point = candidate.transform.position;
            bool outside = preferOutside && ((Vector2)(point - origin)).sqrMagnitude > limit;
            if (outsideFound && !outside)
                continue;

            int count = 0;
            foreach (var monster in targetCandidates)
            {
                if (((Vector2)(monster.transform.position - point)).sqrMagnitude <= limit)
                    count++;
            }

            if (count > best || (outside && !outsideFound))
            {
                best = count;
                selected = candidate;
                outsideFound = outside;
            }
        }
        return selected;
    }

    #endregion

    #region 1등급 스킬

    // 워터볼
    public void WaterBolt()
    {
        if (!TryStartSkill(SkillType.WaterBolt, out var cooldown))
            return;

        StartCoroutine(FireWaterBolts(PickRandomTarget(), cooldown));
    }

    private IEnumerator FireWaterBolts(MonsterController firstTarget, SkillCooldown cooldown)
    {
        const int shotCount = 3;
        const float delay = 0.15f;
        var interval = new WaitForSeconds(delay);
        cooldown.SetCastTimeLeft((shotCount - 1) * delay);
        double damage = GetSkillDamage(SkillType.WaterBolt);

        for (int i = 0; i < shotCount; i++)
        {
            // 첫 발은 즉시 발사하고, 두 번째 발부터 발사 간격만큼 기다립니다.
            if (i > 0)
                yield return interval;

            // 발사할 때마다 현재 범위 안의 몬스터 중 한 마리를 랜덤으로 선택합니다.
            var target = i == 0 ? firstTarget : FindSkillTarget();
            if (target == null)
                break;

            var bolt = skillPool.Spawn(waterBoltPrefab.transform, castPoint.position, Quaternion.identity);

            bolt.GetComponent<ProjectileController>().Init(target, damage);
        }

        // 도중에 대상이 사라져도 재사용 대기 상태로 넘어갑니다.
        cooldown.Finish();
    }

    // 체인라이트닝
    public void ChainLightning()
    {
        if (!TryStartSkill(SkillType.ChainLightning, out var cooldown))
            return;

        var target = PickRandomTarget();

        var lightning = skillPool.Spawn(chainLightningPrefab.transform, target.transform.position, Quaternion.identity);

        var skillObject = lightning.GetComponent<ChainLightning>();
        skillObject.cooldown = cooldown;
        skillObject.Init(this, target, GetSkillDamage(SkillType.ChainLightning));
    }

    // 지면폭발
    public void EarthExplosion()
    {
        if (!TryStartSkill(SkillType.EarthExplosion, out var cooldown))
            return;

        var target = PickRandomTarget();

        var earthExplosion = skillPool.Spawn(earthExplosionPrefab.transform, target.transform.position, earthExplosionPrefab.transform.rotation);

        var skillObject = earthExplosion.GetComponent<AreaDamageSkill>();
        skillObject.cooldown = cooldown;
        skillObject.Init(GetSkillDamage(SkillType.EarthExplosion), targetLayer);
    }

    #endregion

    #region 2등급 스킬

    // 아이스필드
    public void CastIceField()
    {
        if (!TryStartSkill(SkillType.IceField, out var cooldown))
            return;

        var target = PickRandomTarget();

        // 설치 시점의 몬스터 위치에 고정하고 프리팹의 회전값을 유지합니다.
        var field = skillPool.Spawn(iceFieldPrefab.transform, target.transform.position,
            iceFieldPrefab.transform.rotation);

        // 장판을 설치한 순간의 공격력으로 주기 피해를 시작합니다.
        var skillObject = field.GetComponent<AreaDamageSkill>();
        skillObject.cooldown = cooldown;
        skillObject.InitIceField(GetSkillDamage(SkillType.IceField), targetLayer);
    }

    // 별똥별
    public void Starfall()
    {
        if (!TryStartSkill(SkillType.Starfall, out var cooldown))
            return;

        StartCoroutine(FireFallingStars(PickRandomTarget(), cooldown));
    }

    private IEnumerator FireFallingStars(MonsterController firstTarget, SkillCooldown cooldown)
    {
        const int starCount = 5;
        var camera = Camera.main;
        const float delay = 0.18f;
        var interval = new WaitForSeconds(delay);
        cooldown.SetCastTimeLeft((starCount - 1) * delay);
        double damage = GetSkillDamage(SkillType.Starfall);

        for (int i = 0; i < starCount; i++)
        {
            if (i > 0)
                yield return interval;

            // 매 발마다 범위 안의 살아 있는 적을 다시 뽑습니다.
            var target = i == 0 ? firstTarget : FindSkillTarget();
            if (target == null)
                break;

            Vector3 targetPosition = target.transform.position;
            Vector3 viewport = camera.WorldToViewportPoint(targetPosition);

            // 타겟과 같은 깊이에서 화면 상단보다 조금 위에 출발점을 잡습니다.
            viewport.y = 1.08f;
            Vector3 startPosition = camera.ViewportToWorldPoint(viewport);
            startPosition += camera.transform.right * 3;

            var star = skillPool.Spawn(fallingStarPrefab.transform, startPosition,
                fallingStarPrefab.transform.rotation);

            star.GetComponent<FallingStar>().Init(skillPool, target, damage);
        }

        // 도중에 대상이 사라져도 재사용 대기 상태로 넘어갑니다.
        cooldown.Finish();
    }

    // 마력 비약
    public void MagicPotion()
    {
        if (!TryStartSkill(SkillType.MagicPotion, out _))
            return;

        var skill = myChar.SkillDataMgr.GetTemplate((int)SkillType.MagicPotion);
        myChar.ApplyMagicPotion(skill.GetSkillValue(myChar.SkillLevels[skill.Index]), skill.DuringCasting);

        // 마력 포션을 마시는 소리입니다. 클립과 음량은 MagicPotionEffect 프리팹에서 바꿉니다.
        magicPotionEffect.GetComponent<SkillSound>().PlayCastSound();
    }

    #endregion

    #region 3등급 스킬

    public void CastDice()
    {
        if (!TryStartSkill(SkillType.Dice, out var cooldown))
            return;

        var target = PickRandomTarget();

        // 선택한 몬스터의 위치에 주사위를 꺼내고 낙하 연출을 시작합니다.
        var dice = skillPool.Spawn(fallingDicePrefab.transform, target.transform.position, Quaternion.identity);
        var skillObject = dice.GetComponent<Dice>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(this, skillPool, GetSkillDamage(SkillType.Dice), targetLayer);
    }

    public void CastSpaceShatter()
    {
        if (!TryStartSkill(SkillType.SpaceShatter, out var cooldown))
            return;

        Vector3 center = FindDenseTarget(spaceShatterPrefab.HitRadius).transform.position;

        // 여기서는 균열의 위치만 결정합니다.
        // 섬광이 터지는 순간의 범위 검사와 1회 피해는 SpaceShatterSkill이 담당합니다.
        var shatter = skillPool.Spawn(
            spaceShatterPrefab.transform, center, spaceShatterPrefab.transform.rotation);

        var skillObject = shatter.GetComponent<SpaceShatterSkill>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(
            skillPool, GetSkillDamage(SkillType.SpaceShatter), targetLayer);
    }

    public void CastCrystalVolley()
    {
        if (!TryStartSkill(SkillType.CrystalVolley, out var cooldown))
            return;

        // 시전할 때마다 대상 순서를 섞어서 서로 다른 몬스터에게 먼저 한 발씩 배정합니다.
        for (int i = targetCandidates.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            var temp = targetCandidates[i];
            targetCandidates[i] = targetCandidates[randomIndex];
            targetCandidates[randomIndex] = temp;
        }

        // 동시에 발사되는 6발은 같은 시점의 공격력을 사용합니다.
        double damage = GetSkillDamage(SkillType.CrystalVolley);

        for (int i = 0; i < 6; i++)
        {
            // 0·2·4번째 탄은 왼쪽, 1·3·5번째 탄은 오른쪽으로 퍼집니다.
            int side = i % 2 == 0 ? -1 : 1;

            // 각 방향의 세 발에 0, 1, 2를 배정해 서로 다른 곡선을 그리게 합니다.
            int lane = i / 2;

            // 적이 6마리 이상이면 모두 다른 적에게 발사합니다.
            // 적이 부족하면 목록 처음부터 다시 배정하므로 보스 한 마리에는 6발 모두 갑니다.
            var target = targetCandidates[i % targetCandidates.Count];

            // 6발 모두 같은 프레임에 같은 castPoint에서 출발합니다.
            var projectile = skillPool.Spawn(
                volleyProjectilePrefab.transform, castPoint.position, Quaternion.identity);

            projectile.GetComponent<VolleyProjectile>().Fire(skillPool, target, damage, side, lane);
        }

        // 여섯 발의 발사가 끝나면 비행 중에도 쿨타임이 흐릅니다.
        cooldown.Finish();
    }

    #endregion

    #region 4등급 스킬

    public void CastInferno()
    {
        if (infernoPrefab == null)
            return;

        if (!TryStartSkill(SkillType.Inferno, out var cooldown))
            return;

        var target = PickRandomTarget();

        var tornado = skillPool.Spawn(infernoPrefab.transform, target.transform.position, Quaternion.identity);
        var skillObject = tornado.GetComponent<Inferno>();
        skillObject.cooldown = cooldown;
        skillObject.Init(skillPool, target, GetSkillDamage(SkillType.Inferno), targetLayer,
            myChar.SkillDataMgr.GetTemplate((int)SkillType.Inferno).DuringCasting);
    }

    public void CastMagicClaw()
    {
        if (magicClawPrefab == null)
            return;

        if (!TryStartSkill(SkillType.MagicClaw, out var cooldown))
            return;

        var target = PickRandomTarget();

        StartCoroutine(SummonMagicClaw(target, cooldown));
    }

    private IEnumerator SummonMagicClaw(MonsterController target, SkillCooldown cooldown)
    {
        double damage = GetSkillDamage(SkillType.MagicClaw);
        const int clawCount = 3;
        const float delay = 0.3f;
        var interval = new WaitForSeconds(delay);
        cooldown.SetCastTimeLeft((clawCount - 1) * delay + magicClawPrefab.LastHitDelay);
        var selected = new Dictionary<MonsterController, uint>(3);

        for (int i = 0; i < clawCount; i++)
        {
            if (i > 0)
            {
                yield return interval;
                CollectTargetsInRange();
                if (targetCandidates.Count == 0)
                    break;

                // 한 번씩 선택한 뒤에만 재선택합니다. 풀에서 새로 나온 적은 다른 대상으로 봅니다.
                for (int j = targetCandidates.Count - 1; j >= 0; j--)
                {
                    var candidate = targetCandidates[j];
                    if (selected.TryGetValue(candidate, out uint version) && version == candidate.SpawnVersion)
                        targetCandidates.RemoveAt(j);
                }

                if (targetCandidates.Count == 0)
                {
                    selected.Clear();
                    target = FindSkillTarget();
                    if (target == null)
                        break;
                }
                else
                {
                    target = targetCandidates[Random.Range(0, targetCandidates.Count)];
                }
            }

            selected[target] = target.SpawnVersion;
            var claw = skillPool.Spawn(magicClawPrefab.transform, target.transform.position, Quaternion.identity);
            cooldown.AddAttack();
            var skillObject = claw.GetComponent<MagicClaw>();
            skillObject.cooldown = cooldown;
            skillObject.Init(skillPool, damage, targetLayer);
        }

        // 소환을 마치면 남아 있는 발톱의 마지막 타격까지 기다립니다.
        cooldown.Finish();
    }

    public void MagicOverdrive()
    {
        if (!TryStartSkill(SkillType.MagicOverdrive, out _))
            return;

        var skill = myChar.SkillDataMgr.GetTemplate((int)SkillType.MagicOverdrive);
        myChar.ApplyMagicOverdrive(skill.GetSkillValue(myChar.SkillLevels[skill.Index]), skill.DuringCasting);

        magicOverdriveStart.gameObject.SetActive(true);
        magicOverdriveStart.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        magicOverdriveStart.Play(true);
        magicOverdriveEffect.SetActive(true);

        // 마력 폭주 소리입니다. 클립과 음량은 MagicAuraYellow 프리팹에서 바꿉니다.
        magicOverdriveEffect.GetComponent<SkillSound>().PlayCastSound();
    }

    #endregion

    #region 5등급 스킬

    public void CastFireWhale()
    {
        if (!TryStartSkill(SkillType.FireWhale, out var cooldown))
            return;

        Vector3 center = FindDenseTarget(fireWhalePrefab.HitRadius).transform.position;
        var whale = skillPool.Spawn(fireWhalePrefab.transform, center, Quaternion.identity);
        var skillObject = whale.GetComponent<FireWhale>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(this, skillPool, GetSkillDamage(SkillType.FireWhale), targetLayer);
    }

    public Vector3 FindWhaleLanding(Vector3 origin, float radius)
    {
        CollectTargetsInRange();
        var target = FindDenseTarget(radius, origin, true);
        return target ? target.transform.position : origin;
    }

    public void CastArcaneBuster()
    {
        if (!TryStartSkill(SkillType.ArcaneBuster, out var cooldown))
            return;

        // 고래와 같은 밀집도 계산을 사용하되, 적중 전에는 선택한 몬스터를 추적합니다.
        var target = FindDenseTarget(arcaneOrbPrefab.SplitRadius);
        var orb = skillPool.Spawn(arcaneOrbPrefab.transform, castPoint.position, Quaternion.identity);
        var skillObject = orb.GetComponent<ArcaneBuster>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(this, skillPool, target, GetSkillDamage(SkillType.ArcaneBuster), targetLayer);
    }

    public void CastShadowDevourer()
    {
        if (!TryStartSkill(SkillType.ShadowDevourer, out var cooldown))
            return;

        SpawnDevourer(PickRandomTarget(), 1, GetSkillDamage(SkillType.ShadowDevourer), cooldown);
    }

    public void SpawnDevourer(MonsterController prey, int number, double damage, SkillCooldown cooldown)
    {
        if (prey == null || !prey.IsTargetable)
        {
            cooldown.Finish();
            return;
        }

        var wolf = skillPool.Spawn(shadowDevourerPrefab.transform, prey.transform.position, Quaternion.identity);
        var skillObject = wolf.GetComponent<ShadowDevourer>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(this, skillPool, damage, targetLayer, prey, number);
    }

    // 보스 외에 살아 있는 몬스터가 있으면 일반 처치 조건을 적용합니다.
    public bool IsOnlyBoss(MonsterController boss)
    {
        if (PoolManager.Pools.TryGetValue("Monster", out var monsters))
        {
            foreach (Transform item in monsters)
            {
                var monster = item.GetComponent<MonsterController>();
                if (monster != null && monster != boss && monster.IsTargetable)
                    return false;
            }
        }
        return true;
    }

    #endregion

    #region 6등급 스킬

    public void CastThunderPhoenix()
    {
        if (!TryStartSkill(SkillType.ThunderPhoenix, out var cooldown))
            return;

        var target = PickRandomTarget();

        // 첫 돌진은 마법사 뒤에서 출발합니다.
        Vector3 direction = target.transform.position - castPoint.position;
        direction.z = 0f;
        Vector3 start = castPoint.position - direction.normalized * 0.7f;
        var phoenix = skillPool.Spawn(thunderPhoenixPrefab.transform, start, Quaternion.identity);
        var skillObject = phoenix.GetComponent<ThunderPhoenix>();
        skillObject.cooldown = cooldown;
        skillObject.Cast(this, skillPool, GetSkillDamage(SkillType.ThunderPhoenix), targetLayer);
    }

    public void CastAstralBit()
    {
        if (!TryStartSkill(SkillType.AstralBit, out var cooldown))
            return;

        // 범위 안에 공격할 적이 있을 때만 소환합니다.

        if (!bit || !bit.gameObject.activeSelf)
            bit = skillPool.Spawn(astralBitPrefab.transform, castPoint.position, Quaternion.identity)
                .GetComponent<AstralBit>();

        bit.cooldown = cooldown;
        var skill = myChar.SkillDataMgr.GetTemplate((int)SkillType.AstralBit);
        bit.Cast(this, skillPool, castPoint, skill.DuringCasting);
    }

    public void CastEclipse()
    {
        if (!TryStartSkill(SkillType.Eclipse, out _))
            return;

        // Player 자식으로 배치한 일식을 켜고, 재시전 시 지속시간만 갱신합니다.
        if (!eclipseEffect.gameObject.activeSelf)
            eclipseEffect.gameObject.SetActive(true);
        var skill = myChar.SkillDataMgr.GetTemplate((int)SkillType.Eclipse);
        eclipseEffect.Cast(myChar, skill.GetSkillValue(myChar.SkillLevels[skill.Index]), skill.DuringCasting);
    }

    #endregion

    // 씬에서 SkillManager를 선택하면 첫 대상을 찾는 범위를 표시합니다.
    private void OnDrawGizmosSelected()
    {
        if (castPoint == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(castPoint.position, skillRange);
    }
}
