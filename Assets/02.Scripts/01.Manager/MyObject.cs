using BackEnd;
using LayerLab.ArtMakerUnity;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class MyObject : MonoBehaviour
{
    /********************************** 싱 글 톤 *******************************************/
    private static MyObject s_MyObject = null;
    public static MyObject MyChar
    {
        get
        {
            if (s_MyObject == null)
            {
                s_MyObject = FindAnyObjectByType<MyObject>();
                if (s_MyObject == null)
                {
                    GameObject obj = new GameObject("MyChar");
                    s_MyObject = obj.AddComponent<MyObject>();
                }
            }
            return s_MyObject;
        }
    }
    /*************************************************************************************/

    public int ForgeLevel = 1;
    public int CurrentUpgradeForgeCnt = 0;              // 등급 강화진행도
    public long ForgeUpgradeStartedAtUtcMs;             // 등급 강화를 시작한 UTC 시간

    public double Gold;
    public int Gem;
    public int Orihalcon = 100;
    public int SkillBook;

    [Header("던전")]
    // 던전 순서는 BackgroundManager의 Dungeon Maps와 같습니다.
    public const int DungeonMaxKey = 2;     // 던전마다 가질 수 있는 열쇠 수
    public int[] DungeonFloors = { 1 };     // 지금 도전할 층. 클리어하면 1씩 오릅니다.
    public int[] DungeonKeys = { DungeonMaxKey };   // 남은 열쇠. 보상을 받을 때만 1개 줄어듭니다.

    public int LanguageNum = 0;
    [Header("스테이지")]
    [SerializeField] private int currentMonsterCount;           // 현재 살아 있는 몬스터 수

    public StageTier CurrentStageTier = StageTier.Normal;       // 현재 스테이지 등급
    public int CurrentStage = 1;                                // 현재 등급 안의 스테이지
    public int CurrentWave = 1;                                 // 현재 스테이지의 웨이브
    public int CurrentRound = 20;                               // 현재 스테이지의 라운드
    public int MaxEnemyCnt = 60;                                // 최대 소환 가능 몬스터 수
    public float BossTimeLimit = 60f;                                // 보스 생존 시간
    public int CurrentMonsterCount => currentMonsterCount;

    [Header("현재 능력치")]

    public double TotalAttack;         // 공격력
    public float TotalCriticalRate;    // 크리티컬 확률
    public float TotalAttackSpeed = 1.5f; // 장비 옵션까지 반영한 최종 배율


    public float BaseCriticalRate = 0f;       // 장비 없이 가지는 기본 확률(%)
    public float BaseAttackSpeed = 1.5f;  // 기본 공격 애니메이션 배율
    public float CriticalDamageMultiplier = 2f; // 크리티컬 발생 시 데미지 배율
    [Header("스킬")]
    // SkillTable index 순서입니다. 모두 미보유로 시작하고 소환으로 얻으면 1레벨이 됩니다.
    // 0은 미보유, 1~100은 현재 스킬 레벨입니다.
    public int[] SkillLevels;
    public SkillType[] SkillSet = { SkillType.None, SkillType.None, SkillType.None };
    // 강화 재료로 모아 둔 스킬별 수량입니다. 강화 버튼을 누르기 전까지 줄지 않습니다.
    public int[] SkillCounts;
    public int SkillSummonLevel = 1;    // 스킬 소환 레벨
    public int SkillSummonCnt = 0;      // 다음 소환 레벨까지 쌓인 소환 횟수
    [Header("장비 인덱스")]
    public PartsCategory[] categories;

    public int EyeIndex = -1;               //눈
    public int HairIndex = -1;              //헤어
    public int BeardIndex = -1;             //수염

    public EquipmentSlotType SelectEquipmentType;
    public Equipment EquippedWeapon = new Equipment();   //무기
    public Equipment EquippedHelmet = new Equipment();   //투구
    public Equipment EquippedChest = new Equipment();    //갑옷
    public Equipment EquippedBoots = new Equipment();    //신발
    public Equipment EquippedRing = new Equipment();     //반지
    public Equipment EquippedAmulet = new Equipment();   //목걸이
    public Equipment EquippedBelt = new Equipment();     //벨트
    public Equipment EquippedShield = new Equipment();   //방패[보조무기]
    
    public Equipment EquippedWing = new Equipment();    //날개

    [Header("코스튬 인덱스")]
    public PartsType CostumeWeaponType;
    public int CostumeWeapon = -1;
    public PartsType CostumeLeftItemType;
    public int CostumeLeftItemIndex = -1;
    public int CostumeChestIndex = -1;
    public int CostumeHelmetIndex = -1;

    public List<Equipment> ForgeEquipments = new List<Equipment>();

    [Header("시간 관련")]
    // 서버에서 마지막으로 받아온 UTC 시각
    private DateTime baseServerTime;

    // 서버 시간을 받아온 순간의 실행 경과 시간
    private double baseRealtime;

    [Header("방치 보상")]
    public DateTime lastIdleRewardTime;

    public float OfflineRewardMaxHours = 4f; // 기본 최대 4시간
    public float OfflineRewardBonusHours = 0f; // 스킬트리로 추가할 시간

    [Header("환경 설정")]
    public bool BGMSound = false;
    public bool EffectSound = false;

    //==================== 엑셀관련 =====================
    public TextDataTemplateMgr TextDataMgr;
    public UpgradeTemplateMgr UpgradeDataMgr;
    public SkillTemplateMgr SkillDataMgr;
    public SkillSummonTemplateMgr SkillSummonDataMgr;
    public EquipmentLvTierTemplateMgr LvTierDataMgr;
    public EquipmentValueTemplateMgr EquipmentValueDataMgr;

    private void Awake()
    {
        if (s_MyObject != null && s_MyObject != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);

        TextDataMgr = new TextDataTemplateMgr();
        UpgradeDataMgr = new UpgradeTemplateMgr();
        SkillDataMgr = new SkillTemplateMgr();
        SkillSummonDataMgr = new SkillSummonTemplateMgr();
        LvTierDataMgr = new EquipmentLvTierTemplateMgr();
        EquipmentValueDataMgr = new EquipmentValueTemplateMgr();

        OnLoadDataMgr();
        // 모든 스킬은 0레벨(미보유)로 시작합니다.
        SkillLevels = new int[SkillDataMgr.GetCount()];
        SkillCounts = new int[SkillLevels.Length];

        // 보유 스킬의 공격력까지 합산하므로 스킬 레벨을 정한 뒤에 계산합니다.
        RefreshEquipmentStats();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        Gold = 1000000000;
        Gem = 100000;
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    // 최초 로그인 및 백그라운드 복귀 시 호출
    public void InitializeServerTime(Action onComplete = null)
    {
        Backend.Utils.GetServerTime(callback =>
        {
            if (!callback.IsSuccess())
            {
                Debug.LogError("서버 시간 동기화 실패: " + callback);
                return;
            }

            baseServerTime = DateTimeOffset.Parse(
                callback.GetReturnValuetoJSON()["utcTime"].ToString(),
                CultureInfo.InvariantCulture
            ).UtcDateTime;

            baseRealtime = Time.realtimeSinceStartupAsDouble;

            // 시간 동기화 성공 후 다음 로딩 실행
            onComplete?.Invoke();
        });
    }

    // 서버 요청 없이, 필요한 순간에만 현재 시각 계산
    public DateTime GetCurrentServerTime()
    {
        double elapsed = Time.realtimeSinceStartupAsDouble - baseRealtime;
        return baseServerTime.AddSeconds(elapsed);
    }

    // 장비 데이터가 변경되었을 때만 호출해 전투 수치를 갱신합니다.
    public void RefreshEquipmentStats()
    {
        TotalAttack = GetTotalAttack();
        TotalCriticalRate = GetTotalCriticalRate();
        TotalAttackSpeed = CalculateTotalAttackSpeed();
    }

    void OnLoadDataMgr()
    {
        TextDataMgr.OnDataLoad("01_Excel/TextTable");
        UpgradeDataMgr.OnDataLoad("01_Excel/UpgradeTable");
        SkillDataMgr.OnDataLoad("01_Excel/SkillTable");
        SkillSummonDataMgr.OnDataLoad("01_Excel/SkillSummonTable");
        LvTierDataMgr.OnDataLoad("01_Excel/EquipmentLvTier");
        EquipmentValueDataMgr.OnDataLoad("01_Excel/EquipmentValue");
    }

    // 몬스터가 생성되었을 때 현재 몬스터 수 증가
    public void AddMonsterCount()
    {
        currentMonsterCount++;
    }

    // 몬스터가 사망했을 때 현재 몬스터 수 감소
    public void RemoveMonsterCount()
    {
        currentMonsterCount--;

        // 몬스터 수가 음수가 되는 상황 방지
        if (currentMonsterCount < 0)
            currentMonsterCount = 0;
    }

    // 새로운 스테이지가 시작될 때 몬스터 수 초기화
    public void ResetMonsterCount()
    {
        currentMonsterCount = 0;
    }

    private double magicPotionAttack; // 비약으로 추가되는 공격력
    private float magicPotionEndTime; // 비약 효과가 끝나는 게임 시간

    // 재발동하면 보너스와 종료 시간을 갱신합니다.
    public void ApplyMagicPotion(double bonusAttack, float duration)
    {
        magicPotionAttack = bonusAttack;
        magicPotionEndTime = Time.time + duration;
    }

    // 평타와 스킬을 발사할 때 사용하는 실제 공격력입니다.
    private float magicOverdriveEndTime;
    private double magicOverdriveDamage;

    public bool IsMagicOverdriveActive => Time.time < magicOverdriveEndTime;

    // 재발동 시 추가 피해를 누적하지 않고 종료 시각을 갱신합니다.
    public void ApplyMagicOverdrive(double bonusDamage, float duration)
    {
        magicOverdriveDamage = bonusDamage;
        magicOverdriveEndTime = Time.time + duration;
    }

    // 치명타와 스킬 계수 계산이 끝난 실제 타격에만 고정 피해를 더합니다.
    [System.NonSerialized] public EclipseSkill ActiveEclipse;

    public double GetFinalDamage(double damage)
    {
        if (IsMagicOverdriveActive)
            damage += magicOverdriveDamage;

        if (ActiveEclipse != null && ActiveEclipse.IsActive)
            damage += ActiveEclipse.BonusDamage;

        return damage;
    }

    // 맵 전환 시 적용 중인 공격력과 추가 피해 버프를 종료합니다.
    public void ClearSkillBuffs()
    {
        magicPotionEndTime = 0f;
        magicPotionAttack = 0;
        magicOverdriveEndTime = 0f;
        magicOverdriveDamage = 0;
        ActiveEclipse = null;
    }

    public bool IsMagicPotionActive => Time.time < magicPotionEndTime;

    public double GetCombatAttack()
    {
        // 비약이 유지되는 동안 현재 장비 공격력에 보너스를 더합니다.
        if (IsMagicPotionActive)
            return TotalAttack + magicPotionAttack;

        return TotalAttack;
    }

    // 현재 착용 중인 모든 장비의 기본 공격력을 합산합니다.
    // 공격할 때 호출하므로 장비를 교체하면 다음 공격부터 반영됩니다.
    public double GetTotalAttack()
    {
        double attack = 0;

        attack += GetEquipmentAttack(EquippedWeapon);   // 무기
        attack += GetEquipmentAttack(EquippedHelmet);   // 투구
        attack += GetEquipmentAttack(EquippedChest);    // 상의
        attack += GetEquipmentAttack(EquippedBoots);    // 신발
        attack += GetEquipmentAttack(EquippedRing);     // 반지
        attack += GetEquipmentAttack(EquippedAmulet);   // 목걸이
        attack += GetEquipmentAttack(EquippedBelt);     // 벨트
        attack += GetEquipmentAttack(EquippedShield);   // 방패
        attack += GetEquipmentAttack(EquippedWing);    // 날개
        attack += GetSkillRetentionAttack();           // 보유 스킬

        return attack;
    }
    //================================================================================================
    //========================================== 스킬 강화 ============================================
    //================================================================================================

    // 보유한 모든 스킬의 공격력 증가량입니다. 장착하지 않아도 적용됩니다.
    public double GetSkillRetentionAttack()
    {
        double attack = 0;

        foreach (var skill in SkillDataMgr.GetTList())
            attack += skill.GetRetentionValue(SkillLevels[skill.Index]);

        return attack;
    }

    // 다음 레벨로 강화할 때 필요한 수량입니다. 최대 레벨이면 0입니다.
    public int GetSkillRequiredCount(SkillType type)
    {
        var data = SkillSummonDataMgr.GetTemplate(SkillLevels[(int)type]);
        return data != null ? data.SkillEnhancement : 0;
    }

    public bool CanUpgradeSkill(SkillType type)
    {
        int required = GetSkillRequiredCount(type);
        return required > 0 && SkillCounts[(int)type] >= required;
    }

    // 강화 버튼을 눌렀을 때만 호출합니다. 한 번에 1레벨만 올리고 남은 수량은 유지합니다.
    public bool UpgradeSkill(SkillType type)
    {
        if (!CanUpgradeSkill(type))
            return false;

        SkillCounts[(int)type] -= GetSkillRequiredCount(type);
        SkillLevels[(int)type]++;
        RefreshEquipmentStats();
        return true;
    }

    // 스킬을 얻었을 때 호출합니다. 처음 얻으면 1레벨이 되고, 이후에는 수량만 쌓입니다.
    public void AddSkill(SkillType type, int count = 1)
    {
        int index = (int)type;
        if (count <= 0)
            return;

        if (SkillLevels[index] <= 0)
        {
            SkillLevels[index] = 1;
            count--;
            RefreshEquipmentStats();
        }

        SkillCounts[index] += count;
    }

    // 강화할 수 있는 스킬이 하나라도 있는지 확인합니다.
    public bool HasUpgradableSkill()
    {
        for (int i = 0; i < SkillLevels.Length; i++)
        {
            if (CanUpgradeSkill((SkillType)i))
                return true;
        }
        return false;
    }

    // 모든 스킬을 가진 수량만큼 끝까지 강화합니다.
    public void UpgradeAllSkills()
    {
        for (int i = 0; i < SkillLevels.Length; i++)
        {
            while (UpgradeSkill((SkillType)i)) { }
        }
    }

    //================================================================================================
    //========================================== 스킬 소환 ============================================
    //================================================================================================

    public const int SkillSummonCost = 200;     // 한 번 소환할 때 쓰는 스킬북 수
    public const int SkillSummonAmount = 5;     // 한 번에 나오는 스킬 수

    // 소환 결과 창에 보여 줄 스킬 한 개의 정보입니다.
    public struct SkillSummonResult
    {
        public SkillType Type;
        public bool IsNew;      // 이번 소환으로 처음 얻은 스킬인지 여부
    }

    public bool CanSummonSkill()
    {
        return SkillBook >= SkillSummonCost;
    }

    // 스킬북을 쓰고 스킬 5개를 뽑습니다. 5개 모두 누르기 전의 소환 레벨 확률을 따릅니다.
    // 뽑은 순서대로 결과를 돌려주며, 스킬북이 부족하면 null입니다.
    public SkillSummonResult[] SummonSkills()
    {
        if (!CanSummonSkill())
            return null;

        SkillBook -= SkillSummonCost;
        var rates = SkillSummonDataMgr.GetTemplate(SkillSummonLevel).GradeRates;

        var results = new SkillSummonResult[SkillSummonAmount];

        for (int i = 0; i < results.Length; i++)
        {
            SkillType type = GetRandomSkill(rates);

            // AddSkill을 호출하면 1레벨이 되므로, 새 스킬인지는 그 전에 확인합니다.
            results[i].Type = type;
            results[i].IsNew = SkillLevels[(int)type] <= 0;
            AddSkill(type);
        }

        AddSkillSummonCount(SkillSummonAmount);
        return results;
    }

    // 확률로 등급을 정한 뒤, 같은 등급의 스킬 중 하나를 같은 확률로 고릅니다.
    private static SkillType GetRandomSkill(float[] rates)
    {
        float total = 0f;
        foreach (float rate in rates)
            total += rate;

        float roll = UnityEngine.Random.Range(0f, total);
        int grade = 0;

        for (int i = 0; i < rates.Length; i++)
        {
            // 확률이 0인 등급은 절대 나오지 않습니다.
            if (rates[i] <= 0f)
                continue;

            grade = i;
            if (roll < rates[i])
                break;

            roll -= rates[i];
        }

        int first = grade * SkillSummonTemplate.SkillsPerGrade;
        return (SkillType)(first + UnityEngine.Random.Range(0, SkillSummonTemplate.SkillsPerGrade));
    }

    // 소환 횟수를 쌓고 필요한 만큼 차면 소환 레벨을 올립니다. 남은 횟수는 다음 레벨로 넘깁니다.
    private void AddSkillSummonCount(int count)
    {
        SkillSummonCnt += count;

        while (true)
        {
            // 최대 레벨은 NextCnt가 0이며 더 이상 횟수를 쌓지 않습니다.
            int required = SkillSummonDataMgr.GetTemplate(SkillSummonLevel).NextCnt;
            if (required <= 0)
            {
                SkillSummonCnt = 0;
                return;
            }

            if (SkillSummonCnt < required)
                return;

            SkillSummonCnt -= required;
            SkillSummonLevel++;
        }
    }

    // 기본 확률과 착용 장비의 크리티컬 확률을 합산합니다.
    // 반환값은 0~100 사이의 퍼센트입니다.
    public float GetTotalCriticalRate()
    {
        float rate = BaseCriticalRate;

        rate += GetEquipmentCriticalRate(EquippedWeapon);
        rate += GetEquipmentCriticalRate(EquippedHelmet);
        rate += GetEquipmentCriticalRate(EquippedChest);
        rate += GetEquipmentCriticalRate(EquippedBoots);
        rate += GetEquipmentCriticalRate(EquippedRing);
        rate += GetEquipmentCriticalRate(EquippedAmulet);
        rate += GetEquipmentCriticalRate(EquippedBelt);
        rate += GetEquipmentCriticalRate(EquippedShield);
        rate += GetEquipmentCriticalRate(EquippedWing);

        return Mathf.Clamp(rate, 0f, 100f);
    }

    // 기본 공격속도에 착용 장비의 공격속도 증가율을 반영합니다.
    // 예: 기본 2배속 + 장비 옵션 합계 20% = 최종 2.4배속
    private float CalculateTotalAttackSpeed()
    {
        float rate = 0f;

        rate += GetEquipmentAttackSpeed(EquippedWeapon);
        rate += GetEquipmentAttackSpeed(EquippedHelmet);
        rate += GetEquipmentAttackSpeed(EquippedChest);
        rate += GetEquipmentAttackSpeed(EquippedBoots);
        rate += GetEquipmentAttackSpeed(EquippedRing);
        rate += GetEquipmentAttackSpeed(EquippedAmulet);
        rate += GetEquipmentAttackSpeed(EquippedBelt);
        rate += GetEquipmentAttackSpeed(EquippedShield);
        rate += GetEquipmentAttackSpeed(EquippedWing);

        float speed = BaseAttackSpeed * (1f + rate / 100f);

        // 잘못된 값으로 공격 애니메이션이 멈추거나 역재생되지 않도록 합니다.
        return Mathf.Max(0.01f, speed);
    }

    // 장비 하나의 기본 공격력을 반환합니다.
    // 비어 있는 장비와 공격력이 아닌 기본 옵션은 합산에서 제외합니다.
    private double GetEquipmentAttack(Equipment equipment)
    {
        if (equipment == null || !equipment.IsValid())
            return 0;

        if (equipment.MainStatusType != EquipmentStatusType.Attack)
            return 0;

        // 제작 시 CSV와 레벨 배율이 이미 적용된 값입니다.
        // 여기서 레벨 배율을 다시 적용하지 않습니다.
        return equipment.MainStatusValue;
    }

    // 장비 하나에 붙은 크리티컬 확률 옵션을 합산합니다.
    // 옵션 값이 5라면 크리티컬 확률에 5%포인트를 추가합니다.
    private float GetEquipmentCriticalRate(Equipment equipment)
    {
        if (equipment == null || !equipment.IsValid())
            return 0f;

        if (equipment.Options == null)
            return 0f;

        float rate = 0f;

        foreach (EquipmentOption option in equipment.Options)
        {
            if (option == null)
                continue;

            if (option.OptionType == EquipmentOptionType.CriticalRate)
                rate += option.Value;
        }

        return rate;
    }

    // 현재 크리티컬 확률로 공격 한 번의 크리티컬 여부를 결정합니다.
    public bool IsCriticalHit()
    {
        // 확률이 100%이면 반드시 크리티컬이 발생합니다.
        if (TotalCriticalRate >= 100f)
            return true;

        return UnityEngine.Random.value < TotalCriticalRate / 100f;
    }

    // 장비 하나에 붙은 공격속도 옵션을 합산합니다.
    // ASPD 옵션 값은 퍼센트 단위로 사용합니다.
    private float GetEquipmentAttackSpeed(Equipment equipment)
    {
        if (equipment == null || !equipment.IsValid())
            return 0f;

        if (equipment.Options == null)
            return 0f;

        float rate = 0f;

        foreach (EquipmentOption option in equipment.Options)
        {
            if (option == null)
                continue;

            if (option.OptionType == EquipmentOptionType.ASPD)
                rate += option.Value;
        }

        return rate;
    }

    //================================================================================================
    //========================================== 서버 저장 관련 =======================================
    //================================================================================================

    //오프라인보상 불러오기
    public void LoadIdleStartTimeUtc()
    {
        Backend.GameData.GetMyData("IdleData", new Where(), callback =>
        {
            if (!callback.IsSuccess())
            {
                Debug.LogError("방치 데이터 불러오기 실패: " + callback);
                return;
            }

            var rows = callback.FlattenRows();

            if (rows.Count > 0)
            {
                var row = rows[0];

                // 수정할 데이터의 inDate 보관
                InDateManager.Set("IdleData", row["inDate"].ToString());

                // 기존 누적 시작 시각 복원
                lastIdleRewardTime = DateTimeOffset.Parse(row["LastIdleRewardTime"].ToString(), CultureInfo.InvariantCulture).UtcDateTime;

                // 순차 로딩을 사용한다면 여기서 다음 로딩 실행
                return;
            }

            // 서버 시간 받아서 사용하기
            DateTime startUtc = GetCurrentServerTime();

            Param data = new Param
            {
                { "LastIdleRewardTime", startUtc.ToString("o") }
            };

            Backend.GameData.Insert("IdleData", data, insertCallback =>
            {
                if (!insertCallback.IsSuccess())
                {
                    Debug.LogError("방치 데이터 생성 실패: " + insertCallback);
                    return;
                }

                InDateManager.Set("IdleData", insertCallback.GetInDate());

                lastIdleRewardTime = startUtc;

                // 순차 로딩을 사용한다면 여기서 다음 로딩 실행
            });
        });
    }
    //오프라인보상 저장하는 부분
    public void SaveIdleStartTimeUtc(DateTime startUtc, Action<bool> onComplete = null)
    {
        Param data = new Param
        {
            { "LastIdleRewardTime", startUtc.ToString("o") }
        };

        Backend.GameData.UpdateV2("IdleData", InDateManager.Get("IdleData"), Backend.UserInDate, data, callback =>
        {
            bool success = callback.IsSuccess();

            // 저장에 성공한 경우에만 현재 기준 시각 변경
            if (success)
                lastIdleRewardTime = startUtc;
            else
                Debug.LogError("방치 시간 저장 실패: " + callback);

            onComplete?.Invoke(success);
        });
    }


    public string GetLocalizedText(int index)
    {
        var template = TextDataMgr.GetTemplate(index);
        return template != null ? template.Content[LanguageNum].Replace("\\n", "\n") : string.Empty;
    }
}

//단위 변환 코드
public static class CurrencyExtension
{
    public static string ToCurrencyString(this double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "∞";
        if (double.IsNegativeInfinity(value)) return "-∞";

        bool negative = value < 0;
        double number = Math.Abs(value);
        int unitIndex = 0;

        // 1,000마다 다음 단위로 변경
        while (number >= 1000d)
        {
            number /= 1000d;
            unitIndex++;
        }

        // 정수 부분이 1자리면 소수점 2자리,
        // 2자리면 소수점 1자리, 3자리면 소수점 없음
        //int decimals = number < 10d ? 2 : number < 100d ? 1 : 0;
        int decimals = unitIndex == 0 ? 1 : number < 10d ? 2 : number < 100d ? 1 : 0;


        number = Math.Round(number, decimals, MidpointRounding.AwayFromZero);

        // 예: 999.9k → 반올림 후 1m
        if (number >= 1000d)
        {
            number /= 1000d;
            unitIndex++;
        }

        // 반올림으로 정수 자릿수가 바뀌었을 수 있으므로 다시 결정
        string format = unitIndex == 0 ? "0.#"
                        : number < 10d ? "0.##"
                        : number < 100d ? "0.#"
                        : "0";

        string sign = negative && number != 0d ? "-" : "";

        return sign + number.ToString(format, CultureInfo.InvariantCulture) + GetUnit(unitIndex);
    }

    private static string GetUnit(int index)
    {
        switch (index)
        {
            case 0: return "";
            case 1: return "k";
            case 2: return "m";
            case 3: return "b";
            case 4: return "t";
            case 5: return "q";
        }

        // 6번 단위부터 aa → ab → ... → az → ba → ... → zz → aaa
        int number = index - 6 + 27;
        string unit = "";

        while (number > 0)
        {
            number--;
            unit = (char)('a' + number % 26) + unit;
            number /= 26;
        }

        return unit;
    }
    public static string ToCurrencyString(this int value)
    {
        return ToCurrencyString((double)value);
    }

    public static string ToCurrencyString(this float value)
    {
        return ToCurrencyString((double)value);
    }

    public static string ToCurrencyString(this long value)
    {
        return ToCurrencyString((double)value);
    }
}