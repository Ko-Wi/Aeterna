using System;
using System.Collections.Generic;
using UnityEngine;

public class ForgeManager : MonoBehaviour
{
    /********************************** 싱 글 톤 *******************************************/
    private static ForgeManager _instance;

    public static ForgeManager Instance
    {
        get
        {
            if (_instance == null)
                Debug.LogError("ForgeManager Singleton == null");

            return _instance;
        }
    }
    /*************************************************************************************/

    private MyObject myChar;
    private GameManager gameManager;
    private UiManager uiManager;
    [SerializeField] private PlayerController playerController;

    [SerializeField] private CoinDropEffect coinDropEffectPrefab;

    // 단조에서 뽑을 수 있는 추가 옵션입니다.
    // 장비 상세창에서도 이 순서대로 옵션을 표시합니다.
    public readonly EquipmentOptionType[] ForgeOptionTypes =
    {
        EquipmentOptionType.CriticalRate,
        EquipmentOptionType.CriticalDamage,
        EquipmentOptionType.BlockRate,
        EquipmentOptionType.DoubleAttack,
        EquipmentOptionType.Damage,
        EquipmentOptionType.ASPD,
        EquipmentOptionType.SkillCoolTime,
        EquipmentOptionType.SkillDamage,
        EquipmentOptionType.MultiShot,
        EquipmentOptionType.MultiShotRate,
        EquipmentOptionType.StunRate,
        EquipmentOptionType.Defense,
        EquipmentOptionType.BasicDamage
    };

    private void Awake()
    {
        _instance = this;
    }

    private void Start()
    {
        myChar = MyObject.MyChar;
        gameManager = GameManager.Instance;
        uiManager = UiManager.Instance;
    }

    private void Update()
    {

    }
    //현재 보여지는 장비 가져오기
    private Equipment GetCurrentForgeEquipment()
    {
        if (myChar.ForgeEquipments == null || myChar.ForgeEquipments.Count == 0)
            return null;

        return myChar.ForgeEquipments[myChar.ForgeEquipments.Count - 1];
    }

    //장비 장착 클릭 이벤트
    public void OnClickEquipForgeEquipment()
    {
        Equipment newEquipment = GetCurrentForgeEquipment();

        if (newEquipment == null)
            return;

        Equipment oldEquipment = EquipAndGetOldEquipment(newEquipment);

        int currentIndex = myChar.ForgeEquipments.Count - 1;

        if (oldEquipment != null && oldEquipment.IsValid())
        {
            // 기존 장착 장비가 있으면 현재 단조 결과 위치에 기존 장비를 넣음
            myChar.ForgeEquipments[currentIndex] = oldEquipment;
        }
        else
        {
            // 기존 장착 장비가 없으면 새 장비만 장착하고 결과 목록에서 제거
            myChar.ForgeEquipments.RemoveAt(currentIndex);
        }

        ShowNextForgeEquipment();
        uiManager.EquippedSlotSet(newEquipment);

        if (playerController != null)
            playerController.ApplyEquipFromMyChar();

        // 변경된 착용 장비를 기준으로 공격력과 크리티컬 확률을 갱신합니다.
        myChar.RefreshEquipmentStats();
    }

    //장비 장착 눌렀을때 장착처리해주기 [장비장착 or 장비교환]
    private Equipment EquipAndGetOldEquipment(Equipment newEquipment)
    {
        Equipment oldEquipment = null;

        switch (newEquipment.SlotType)
        {
            case EquipmentSlotType.Wand:
            case EquipmentSlotType.Staff:
                oldEquipment = myChar.EquippedWeapon;
                myChar.EquippedWeapon = newEquipment;
                break;

            case EquipmentSlotType.Shield:
                oldEquipment = myChar.EquippedShield;
                myChar.EquippedShield = newEquipment;
                break;

            case EquipmentSlotType.Helmet:
                oldEquipment = myChar.EquippedHelmet;
                myChar.EquippedHelmet = newEquipment;
                break;

            case EquipmentSlotType.Chest:
                oldEquipment = myChar.EquippedChest;
                myChar.EquippedChest = newEquipment;
                break;

            case EquipmentSlotType.Boots:
                oldEquipment = myChar.EquippedBoots;
                myChar.EquippedBoots = newEquipment;
                break;

            case EquipmentSlotType.Ring:
                oldEquipment = myChar.EquippedRing;
                myChar.EquippedRing = newEquipment;
                break;

            case EquipmentSlotType.Amulet:
                oldEquipment = myChar.EquippedAmulet;
                myChar.EquippedAmulet = newEquipment;
                break;

            case EquipmentSlotType.Belt:
                oldEquipment = myChar.EquippedBelt;
                myChar.EquippedBelt = newEquipment;
                break;

            case EquipmentSlotType.Wing:
                oldEquipment = myChar.EquippedWing;
                myChar.EquippedWing = newEquipment;
                break;
        }

        return oldEquipment;
    }

    private void ShowNextForgeEquipment()
    {
        Equipment nextEquipment = GetCurrentForgeEquipment();

        if (nextEquipment == null)
        {
            uiManager.SummonEquipment.SetActive(false);
            return;
        }
        uiManager.SummonUiSet();
    }
    //동전 드랍효과 및 장비판매
    public void OnClickSellForgeEquipment()
    {
        Equipment sellEquipment = GetCurrentForgeEquipment();

        if (sellEquipment == null || !sellEquipment.IsValid())
            return;

        int sellPrice = GetSellPrice(sellEquipment);

        int currentIndex = myChar.ForgeEquipments.Count - 1;
        myChar.ForgeEquipments.RemoveAt(currentIndex);

        myChar.Gold += sellPrice;

        // 실제 판매한 가격을 표시
        uiManager.ShowSellPrice(sellPrice);

        if (coinDropEffectPrefab != null)
            coinDropEffectPrefab.SellCoinEffectSetup();

        ShowNextForgeEquipment();
        uiManager.SummonEquipment.SetActive(false);

        // uiManager.GoldUISetup();
    }

    //동전 판매 가격
    private int GetSellPrice(Equipment equipment)
    {
        int gradeIndex = (int)equipment.Grade;
        int level = Mathf.Max(1, equipment.EquipmentLevel);

        int[] gradeBasePrices =
        {
            20,     // Common
            24,     // Magic
            30,     // Rare
            36,     // Heroic
            42,    // Legendary
            50,    // Unique
            58,    // Mythic
            66,   // Ancient
            74,   // Abyssal
            84    // Genesis
        };

        int basePrice = gradeBasePrices[gradeIndex];

        // 1~20: 0단계, 21~40: 1단계, 41~60: 2단계 ...
        int levelStep = (level - 1) / 20;

        int levelBonus = 0;

        if (levelStep > 0)
        {
            int maxBonus = levelStep * 10;

            // 정수 Random.Range의 최댓값은 포함되지 않으므로 +1
            levelBonus = UnityEngine.Random.Range(maxBonus - 2, maxBonus + 1);
        }

        return basePrice + levelBonus;
    }

    //장비 뽑는 부분(종류·등급·인덱스·레벨·옵션을 결정하고, 생성된 장비를 목록에 추가)
    public Equipment ForgeEquipment()
    {
        EquipmentSlotType slotType = GetRandomSummonSlot();
        EquipmentGrade grade = gameManager.GetRandomEquipmentGrade();
        int equipmentIndex = GetRandomIndexByGrade(slotType, grade);
        int equipmentLevel = GetRandomEquipmentLevel(grade);

        EquipmentStatusType statusType = GetMainStatusType(slotType);
        //장비의 기본 능력치 뽑는부분
        double statusValue = GetMainStatusValue(slotType, grade, equipmentLevel);

        List<EquipmentOption> options = CreateRandomOptions(slotType, grade);

        Equipment equipment = new Equipment(
            slotType,
            grade,
            equipmentIndex,
            equipmentLevel,
            statusType,
            statusValue,
            options
        );

        myChar.ForgeEquipments.Add(equipment);

        //Debug.Log($"단조 완료: {slotType} / {grade} / Index: {equipmentIndex} / {statusType}: {statusValue} / Option Count: {options.Count}");
        
        // 장비가 정상적으로 추가되면 오리할콘 1개 소모
        myChar.Orihalcon--;

        return equipment;
    }
    // 무기를 장착한 상태에서 단조로 뽑을 수 있는 부위 목록입니다.
    // 완드와 스태프도 각각 하나의 추첨 대상으로 들어갑니다.
    private static readonly EquipmentSlotType[] summonParts =
    {
        EquipmentSlotType.Wand,
        EquipmentSlotType.Staff,
        EquipmentSlotType.Helmet,
        EquipmentSlotType.Chest,
        EquipmentSlotType.Boots,
        EquipmentSlotType.Ring,
        EquipmentSlotType.Amulet,
        EquipmentSlotType.Belt,
        EquipmentSlotType.Shield
    };

    // 아직 무기를 장착하지 않았을 때 사용하는 추첨 목록입니다.
    // 맨 처음 장비뽑기시 무기를 우선으로 뽑게 하기위함 (1회성 옵션)
    private static readonly EquipmentSlotType[] weaponTypes =
    {
        EquipmentSlotType.Wand,
        EquipmentSlotType.Staff
    };

    // 실제 뽑기와 확률 UI가 같은 추첨 대상 목록을 사용합니다.
    // 현재 상태에서 뽑을 수 있는 부위 목록을 반환합니다.
    // 맨처음 시작시 무기Index는 -1이기떄문에 weaponTypes를 선택하게되고 그뒤로는 랜덤
    public IReadOnlyList<EquipmentSlotType> GetAvailableSummonSlots()
    {
        return myChar.EquippedWeapon.EquipmentIndex == -1 ? weaponTypes : summonParts;
    }

    // 현재 추첨 대상 중 한 부위를 같은 확률로 뽑습니다.
    private EquipmentSlotType GetRandomSummonSlot()
    {
        var parts = GetAvailableSummonSlots();
        return parts[UnityEngine.Random.Range(0, parts.Count)];
    }

    //단조 뽑기의 등급 설정해주는부분
    private int GetRandomIndexByGrade(EquipmentSlotType slotType, EquipmentGrade grade)
    {
        int[] counts = gameManager.GetIndexCountsBySlot(slotType);
        int gradeIndex = (int)grade;

        int minIndex = 0;

        for (int i = 0; i < gradeIndex; i++)
        {
            minIndex += counts[i];
        }

        int maxIndex = minIndex + counts[gradeIndex];

        return UnityEngine.Random.Range(minIndex, maxIndex);
    }

    //단조 뽑기 Lv 설정해주는 부분
    private int GetRandomEquipmentLevel(EquipmentGrade grade)
    {
        var template = myChar.LvTierDataMgr.GetTemplate(myChar.ForgeLevel);

        int tier = 0;

        switch (grade)
        {
            case EquipmentGrade.Common:
                tier = template.Common;
                break;

            case EquipmentGrade.Magic:
                tier = template.Magic;
                break;

            case EquipmentGrade.Rare:
                tier = template.Rare;
                break;

            case EquipmentGrade.Heroic:
                tier = template.Heroic;
                break;

            case EquipmentGrade.Legendary:
                tier = template.Legendary;
                break;

            case EquipmentGrade.Unique:
                tier = template.Unique;
                break;

            case EquipmentGrade.Mythic:
                tier = template.Mythic;
                break;

            case EquipmentGrade.Ancient:
                tier = template.Ancient;
                break;

            case EquipmentGrade.Abyssal:
                tier = template.Abyssal;
                break;

            case EquipmentGrade.Genesis:
                tier = template.Genesis;
                break;
        }

        // Tier는 1~6만 사용
        tier = Mathf.Clamp(tier, 1, 12);

        //창세 단계가아니라면 10씩 랜덤값으로 계산 창세는 20씩
        int levelUnit = grade == EquipmentGrade.Genesis ? 20 : 10;

        int minLv = Mathf.Max(1, (tier - 4) * levelUnit);
        int maxLv = tier * levelUnit;

        // int Random.Range는 max가 미포함이라 +1
        int Lv = UnityEngine.Random.Range(minLv, maxLv + 1);
        return Lv;
    }

    private EquipmentStatusType GetMainStatusType(EquipmentSlotType slotType)
    {
        switch (slotType)
        {
            case EquipmentSlotType.Wand:
            case EquipmentSlotType.Staff:
                return EquipmentStatusType.Attack;

            case EquipmentSlotType.Helmet:
            case EquipmentSlotType.Chest:
            case EquipmentSlotType.Boots:
            case EquipmentSlotType.Shield:
                return EquipmentStatusType.Attack;

            case EquipmentSlotType.Ring:
            case EquipmentSlotType.Amulet:
            case EquipmentSlotType.Belt:
                return EquipmentStatusType.Attack;

            case EquipmentSlotType.Wing:
                return EquipmentStatusType.Attack;
            default:
                return EquipmentStatusType.Attack;
        }
    }
    //뽑은 장비 버튼 눌렸을때 실행해주는 함수[버튼에 이벤트등록]
    public void EquipmentUISet()
    {
        uiManager.SummonUiSet();
    }
    //장비 뽑을때 기본 옵션을 뽑는 부분 EquipmentValueDataMgr에서 값을 받아와서
    //기본옵션 * 1.01^(장비레벨-1)으로 계산해줌
    public double GetMainStatusValue(EquipmentSlotType slotType, EquipmentGrade grade, int level)
    {
        string type = "Armor";

        if (slotType == EquipmentSlotType.Wand || slotType == EquipmentSlotType.Staff)
        {
            type = "Weapon";
        }

        var template = myChar.EquipmentValueDataMgr.GetTemplate(type);

        double baseValue = template.Values[(int)grade];

        double value = baseValue * Math.Pow(1.01, level - 1);

        return value;
    }

    private List<EquipmentOption> CreateRandomOptions(EquipmentSlotType slotType, EquipmentGrade grade)
    {
        List<EquipmentOption> options = new List<EquipmentOption>();

        int optionCount = GetOptionCountByGrade(grade);

        for (int i = 0; i < optionCount; i++)
        {
            EquipmentOptionType optionType = GetRandomOptionType();
            int value = GetRandomOptionValue(optionType);

            options.Add(new EquipmentOption(optionType, value));
        }

        return options;
    }

    public int GetOptionCountByGrade(EquipmentGrade grade)
    {
        switch (grade)
        {
            case EquipmentGrade.Common:
            case EquipmentGrade.Magic:
            case EquipmentGrade.Rare:
                return 0;
            case EquipmentGrade.Heroic:
            case EquipmentGrade.Legendary:
            case EquipmentGrade.Unique:
            case EquipmentGrade.Mythic:
                return 1;
            case EquipmentGrade.Ancient:
            case EquipmentGrade.Abyssal:
            case EquipmentGrade.Genesis:
                return 2;
            default:
                return 0;
        }
    }

    // 장비에 부여할 추가 옵션 종류를 동일한 확률로 추첨합니다.
    private EquipmentOptionType GetRandomOptionType()
    {
        int index = UnityEngine.Random.Range(0, ForgeOptionTypes.Length);
        return ForgeOptionTypes[index];
    }

    // 등급과 관계없이 옵션별 범위 안에서 정수 값을 추첨합니다.
    // 정수 Random.Range는 최댓값을 포함하지 않으므로 상한에 1을 더합니다.
    // 퍼센트 옵션은 1 = 1%, 다중 공격은 횟수, 방어력은 고정 수치로 저장합니다.
    private int GetRandomOptionValue(EquipmentOptionType optionType)
    {
        switch (optionType)
        {
            case EquipmentOptionType.CriticalRate:   // 치명타 확률: 1~12%
                return UnityEngine.Random.Range(1, 13);
            case EquipmentOptionType.CriticalDamage: // 치명타 데미지: 1~80%
                return UnityEngine.Random.Range(1, 81);
            case EquipmentOptionType.BlockRate:      // 방어 확률: 1~5%
                return UnityEngine.Random.Range(1, 6);
            case EquipmentOptionType.DoubleAttack:   // 더블 어택: 1~20%
                return UnityEngine.Random.Range(1, 21);
            case EquipmentOptionType.Damage:         // 데미지: 1~15%
                return UnityEngine.Random.Range(1, 16);
            case EquipmentOptionType.ASPD:           // 공격속도: 1~40%
                return UnityEngine.Random.Range(1, 41);
            case EquipmentOptionType.SkillCoolTime:  // 스킬 쿨타임 감소: 1~7%
                return UnityEngine.Random.Range(1, 8);
            case EquipmentOptionType.SkillDamage:    // 스킬 데미지: 1~30%
                return UnityEngine.Random.Range(1, 31);
            case EquipmentOptionType.MultiShot:      // 다중 공격 횟수: 1~4개
                return UnityEngine.Random.Range(1, 5);
            case EquipmentOptionType.MultiShotRate:  // 다중 공격 확률: 1~20%
                return UnityEngine.Random.Range(1, 21);
            case EquipmentOptionType.StunRate:       // 기절 확률: 1~5%
                return UnityEngine.Random.Range(1, 6);
            case EquipmentOptionType.Defense:        // 방어력: 10~130
                return UnityEngine.Random.Range(10, 131);
            case EquipmentOptionType.BasicDamage:    // 기본 공격력: 1~80%
                return UnityEngine.Random.Range(1, 81);
            default:
                return 0;
        }
    }
}

public enum EquipmentStatusType
{
    Attack
}

public enum EquipmentOptionType
{
    CriticalRate,
    CriticalDamage,
    BlockRate,
    DoubleAttack,
    Damage,
    ASPD,
    SkillCoolTime,
    SkillDamage,
    MultiShot,
    MultiShotRate,
    StunRate,
    Defense,
    BasicDamage
}


[Serializable]
public class EquipmentOption
{
    public EquipmentOptionType OptionType;
    public int Value;

    public EquipmentOption(EquipmentOptionType optionType, int value)
    {
        OptionType = optionType;
        Value = value;
    }
}