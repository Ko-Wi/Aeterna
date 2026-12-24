using DG.Tweening;
using LayerLab.ArtMakerUnity;
using NUnit.Framework;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI.Table;
using Sequence = DG.Tweening.Sequence;

public class UiManager : MonoBehaviour
{
    /********************************** 싱 글 톤 *******************************************/

    private static UiManager _instance;
    public static UiManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<UiManager>();

                if (_instance == null)
                {
                    Debug.LogError("UiManager instance is null. Please ensure an instance of UIManager is present in the scene.");
                }
            }
            return _instance;
        }
    }
    /*************************************************************************************/
    MyObject myChar;
    private SpawnManager spawnManager;
    [SerializeField] private OfflineRewardManager offlineRewardManager;
    private SoundManager soundManager;
    [Header("============UI 포지==========")]
    //뽑힌 장비 보여주는 Panel
    public GameObject SummonEquipment;
    //장비 뽑는 UI부분
    [SerializeField] private Transform SummonPanel;
    [SerializeField] private GameObject SummonBtn;
    [SerializeField] private GameObject EquipBtn;

    [Header("장비 슬롯")]
    public GameObject WeaponSlot;
    public GameObject HelmetSlot;
    public GameObject ChestSlot;
    public GameObject BootsSlot;
    public GameObject RingSlot;
    public GameObject AmuletSlot;
    public GameObject BeltSlot;
    public GameObject ShieldSlot;
    public GameObject WingSlot;

    [Header("장비관련 아이콘 이미지")]
    [Header("===========무기===========")]
    public List<Sprite> axeIcon;
    public List<Sprite> bluntIcon;
    public List<Sprite> spearIcon;
    public List<Sprite> staffIcon;
    public List<Sprite> swordIcon;
    public List<Sprite> wandIcon;
    [Header("===========방어구===========")]
    public List<Sprite> chestIcon;
    public List<Sprite> helmetIcon;
    public List<Sprite> amuletIcon;
    public List<Sprite> ringIcon;
    public List<Sprite> bootsIcon;
    public List<Sprite> beltIcon;
    public List<Sprite> shieldIcon;
    public List<Sprite> subItemIcon;
    [Header("===========날개===========")]
    public List<Sprite> WingIcon;

    [Header("===========메인 전투 UI===========")]
    public TMP_Text WaveText;
    public TMP_Text RoundText;
    public TMP_Text StageText;
    public TMP_Text BossTimerText;
    public GameObject StageCntBar;
    public GameObject BossHpBar;

    // UI 컴포넌트는 시작할 때 한 번만 찾아 보관
    [SerializeField] private Slider stageCountSlider;
    [SerializeField] private Slider bossHealthSlider;
    [SerializeField] private Slider bossTimerSlider;
    [SerializeField] private TMP_Text stageCountText;
    [SerializeField] private TMP_Text bossHealthText;

    // 소환된 보스를 직접 참조
    private MonsterController currentBoss;
    private uint currentBossSpawnVersion;

    // 값이 바뀔 때만 텍스트를 갱신하기 위한 이전 값
    private int displayedWave = -1;
    private int displayedRound = -1;
    private int displayedStage = -1;
    private StageTier displayedTier = (StageTier)(-1);

    private int displayedMonsterCount = -1;
    private int displayedMaxEnemyCount = -1;

    private double displayedBossHp = double.NaN;
    private double displayedBossMaxHp = double.NaN;

    // 이번 보스가 등장했을 때 확정된 제한 시간
    private float bossTime; // 이번 보스전의 남은 시간
    private float bossTimeLimit; // 이번 보스전의 제한 시간 (스테이지와 던전이 다릅니다)
    private bool bossTimerRunning = false;
    private int displayedBossSeconds = -1;

    public GameObject TransitionArea;       //스테이지 클리어실패시 롤백해주는 화면

    [Header("============일반 UI관련==========")]
    public TMP_Text Gold_Text;
    public TMP_Text Gem_Text;
    public TMP_Text Orihalcon_Text;

    [Header("하단 메뉴 알림")]
    public GameObject SkillMenuAlert;       // Character_Tab/Normal 안의 빨간 점

    [Header("판매 금액 표시")]
    public TMP_Text Sell_Text;

    // 화면 밖에 배치할 시작 위치
    public RectTransform SellStartPoint;

    private RectTransform sellTextRect;
    private Vector2 sellTargetPosition;
    private DG.Tweening.Sequence sellSequence;

    [Header("===========방치 보상 관련=============")]
    public GameObject OfflineReward_Panel;
    public GameObject OfflineRewardBtn;

    [Header("============등급 색상==========")]
    public Color[] bgColor;
    public Color[] highLight1Color;

    [Header("전투 스킬")]
    [SerializeField] private Transform SkillPanel;
    [SerializeField] private Sprite[] SkillIcons;

    private SkillManager skillManager;
    private SkillSlotUI[] skillSlots;

    private class SkillSlotUI
    {
        public GameObject normal;
        public GameObject empty;
        public UnityEngine.UI.Image background;
        public UnityEngine.UI.Image icon;
        public UnityEngine.UI.Image coolTime;
        public TMP_Text skillTime;
        public SkillType currentSkill;
        public int previousSeconds;
        public UnityEngine.UI.Image castingBorder;
        public bool isCasting;
    }

    [Header("단조 등업 관련")]
    [SerializeField] private GameObject summonDropRate;
    [SerializeField] private Transform forgeGradeGroup;
    [SerializeField] private TMP_Text forgeCurrentLevelText;
    [SerializeField] private TMP_Text forgeNextLevelText;

    [SerializeField] private GameObject upgradeBtn;
    [SerializeField] private GameObject noneUpgradeBtn;
    [SerializeField] private Transform upgradeSlidePanel;

    private UpgradeTemplate nextForgeUpgrade;                 // 팝업을 갱신할 때 다음 레벨 데이터를 보관합니다.

    [SerializeField] private GameObject tierUpgradeBtn;
    [SerializeField] private Slider forgeTimerSlider;
    [SerializeField] private TMP_Text forgeTimeText;
    [SerializeField] private GameObject skipUpgradeBtn;
    [SerializeField] private GameObject noneSkipUpgradeBtn;
    [SerializeField] private GameObject forgeUpgradeCompleteBtn;
    [SerializeField] private TMP_Text skipUpgradeCostText;
    [SerializeField] private TMP_Text noneSkipUpgradeCostText;

    private const double ForgeSecondsPerGem = 77.0;
    private int displayedForgeSkipCost = -1;
    private int displayedForgeSeconds = -1;                     // 같은 초에 남은 시간 텍스트를 반복해서 갱신하지 않습니다.

    private bool IsForgeUpgrading => myChar.ForgeUpgradeStartedAtUtcMs > 0;

    [SerializeField] private GameObject summonEquipmentList;
    [SerializeField] private Transform forgeTierBtn;

    [SerializeField] private GameObject Summon_Equipment_Info;
    [Header("자동 제작")]
    [SerializeField] private GameObject Auto_Btn;


    [SerializeField] private Color optionUpColor = Color.green;
    [SerializeField] private Color optionDownColor = Color.red;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnDisable()
    {
        sellSequence?.Kill();
        sellSequence = null;

        if (Sell_Text != null)
            Sell_Text.gameObject.SetActive(false);
    }

    void Start()
    {
        myChar = MyObject.MyChar;
        spawnManager = SpawnManager.Instance;
        soundManager = SoundManager.Instance;

        // 에디터에서 배치한 현재 위치를 도착 위치로 저장
        sellTextRect = Sell_Text.rectTransform;
        sellTargetPosition = sellTextRect.anchoredPosition;

        Sell_Text.raycastTarget = false;
        Sell_Text.gameObject.SetActive(false);

        skillManager = FindFirstObjectByType<SkillManager>();
        InitSkillPanel();

        BindForgeEquipmentInfoButtons(); 
    }

    // Update is called once per frame
    void Update()
    {
        //SummonEquipmentSet();

        UIBasicSet();

        if (myChar.ForgeEquipments.Count > 0)
        {
            SummonBtn.SetActive(false);
        }
        else
        {
            SummonBtn.SetActive(true);
        }
    }
    private void LateUpdate()
    {
        ForgeUISet();                //단조 관련 번역을위해 추가
        CostUISet();                        
        StageUISet();                           // 전투 진행 값과 저장된 보스 참조를 읽어 UI 갱신
        UpdateBossTimer();                      // 시간 초과 처리를 먼저 실행
        OfflineUISet();                         //오프라인관련
        SkillUISet();
        SkillMenuAlertSet();                    // 스킬창이 닫혀 있을 때의 알림 점 갱신
        UpdateForgeUpgrade();                   //포지 등급업그레이드창 강화버튼 체크부분
    }
   
    // 슬롯의 자식 오브젝트는 처음 한 번만 찾아 저장합니다.
    private void InitSkillPanel()
    {
        skillSlots = new SkillSlotUI[myChar.SkillSet.Length];

        for (int i = 0; i < skillSlots.Length; i++)
        {
            var frame = SkillPanel.GetChild(i);
            var normal = frame.Find("Normal");
            var bg = normal.Find("Bg(Mask)");

            // 현재 세 슬롯은 모두 사용 가능합니다.
            frame.Find("Lock").gameObject.SetActive(false);
            frame.Find("Disabled").gameObject.SetActive(false);

            var slot = new SkillSlotUI();
            slot.normal = normal.gameObject;
            slot.empty = frame.Find("Empty").gameObject;
            slot.background = bg.GetComponent<UnityEngine.UI.Image>();
            slot.icon = bg.Find("Skill").GetComponent<UnityEngine.UI.Image>();
            slot.coolTime = bg.Find("CoolTime").GetComponent<UnityEngine.UI.Image>();
            slot.castingBorder = normal.Find("CastingBorder").GetComponent<UnityEngine.UI.Image>();
            slot.skillTime = normal.Find("SkillTime").GetComponent<TMP_Text>();
            skillSlots[i] = slot;
            RefreshSkillSlot(i);
        }
    }

    // 스킬 화면에서도 전투 슬롯과 같은 아이콘을 사용합니다.
    public Sprite GetSkillIcon(int skillIndex)
    {
        return SkillIcons[skillIndex];
    }

    // 장착, 교체, 해제 시에만 아이콘과 등급 배경을 변경합니다.
    private void RefreshSkillSlot(int index)
    {
        var slot = skillSlots[index];
        slot.currentSkill = myChar.SkillSet[index];
        slot.castingBorder.fillAmount = 0f;
        slot.isCasting = false;
        slot.previousSeconds = -1;

        bool equipped = slot.currentSkill != SkillType.None;
        slot.normal.SetActive(equipped);
        slot.empty.SetActive(!equipped);
        if (!equipped)
            return;

        // SkillTable은 등급별로 세 스킬씩 등록되어 있습니다.
        int skillIndex = (int)slot.currentSkill;
        slot.icon.sprite = SkillIcons[skillIndex];
        slot.background.color = bgColor[skillIndex / 3];
    }

    private void SkillUISet()
    {
        for (int i = 0; i < skillSlots.Length; i++)
        {
            var slot = skillSlots[i];
            var type = myChar.SkillSet[i];
            if (slot.currentSkill != type)
                RefreshSkillSlot(i);

            if (type == SkillType.None)
                continue;

            // 시전 중에는 아이콘을 가리지 않고 노란 테두리만 시계 방향으로 줄입니다.
            if (skillManager.IsCasting(type))
            {
                if (!slot.isCasting)
                {
                    slot.isCasting = true;
                    slot.previousSeconds = -1;
                    slot.skillTime.text = "";
                    slot.coolTime.fillAmount = 0f;
                }

                // 약 1초마다 테두리의 불투명도를 70~100% 사이에서 부드럽게 조절합니다.
                float alpha = 0.85f + 0.15f * Mathf.Sin(Time.time * Mathf.PI * 2f);
                slot.castingBorder.canvasRenderer.SetAlpha(alpha);
                slot.castingBorder.fillAmount = skillManager.GetCastRatio(type);
                continue;
            }

            // 시전이 끝나면 테두리를 숨기고 기존 쿨타임 게이지와 숫자를 표시합니다.
            if (slot.isCasting)
            {
                slot.isCasting = false;
                slot.castingBorder.fillAmount = 0f;
            }

            slot.coolTime.fillAmount = skillManager.GetCooldownRatio(type);
            int seconds = Mathf.CeilToInt(skillManager.GetRemainingCooldown(type));
            if (slot.previousSeconds == seconds)
                continue;

            slot.previousSeconds = seconds;
            slot.skillTime.text = seconds > 0 ? seconds.ToString() : "";
        }
    }

    // 강화하거나 소환할 수 있는 스킬이 있으면 하단 메뉴에 빨간 점을 켭니다.
    // SkillPanelUI는 스킬창이 닫히면 멈추므로, 항상 켜져 있는 UiManager에서 확인합니다.
    // 점은 Normal의 자식이라 스킬창이 열려 있는 동안에는 Focus에 가려집니다.
    private void SkillMenuAlertSet()
    {
        bool canUse = myChar.HasUpgradableSkill() || myChar.CanSummonSkill();

        // 상태가 바뀐 순간에만 켜고 끕니다.
        if (SkillMenuAlert.activeSelf != canUse)
            SkillMenuAlert.SetActive(canUse);
    }

    public void CostUISet()
    {
        Gold_Text.text = myChar.Gold.ToCurrencyString();
        Gem_Text.text = myChar.Gem.ToCurrencyString();
        Orihalcon_Text.text = myChar.Orihalcon.ToCurrencyString();
    }
    //몬스터 및 스테이지 관련 표시 UI
    public void StageUISet()
    {
        if (myChar == null)
            return;

        // 웨이브: Wave nn/30
        if (displayedWave != myChar.CurrentWave)
        {
            displayedWave = myChar.CurrentWave;

            WaveText.text = $"{myChar.GetLocalizedText(18)} {displayedWave}/30";
        }

        // 라운드: 남은 소환 횟수 표시
        if (displayedRound != myChar.CurrentRound)
        {
            displayedRound = myChar.CurrentRound;

            RoundText.text = displayedRound.ToString();
        }

        // 스테이지 또는 등급이 바뀌었을 때 표시 갱신
        if (displayedStage != myChar.CurrentStage || displayedTier != myChar.CurrentStageTier)
        {
            displayedStage = myChar.CurrentStage;
            displayedTier = myChar.CurrentStageTier;

            StageText.text = $"{GetStageTierText(displayedTier)} - {myChar.GetLocalizedText(19)} {displayedStage}";
        }

        // 보스가 살아 있고, 등록 당시와 같은 소환 개체인지 확인
        bool hasBoss = currentBoss != null && currentBoss.SpawnVersion == currentBossSpawnVersion 
            && currentBoss._enemyCategory == EnemyCategory.Boss && currentBoss.IsTargetable;

        // 던전에서는 보스를 잡거나 시간이 끝나도, 맵에서 나올 때까지 보스 UI를 유지합니다.
        bool showBoss = hasBoss || DungeonManager.Instance.IsInDungeon;

        // 몬스터 Cnt & 보스 UI 중 하나만 표시
        if (StageCntBar != null && StageCntBar.activeSelf != !showBoss)
            StageCntBar.SetActive(!showBoss);

        if (BossHpBar != null && BossHpBar.activeSelf != showBoss)
            BossHpBar.SetActive(showBoss);

        if (hasBoss)
        {
            RefreshBossHealth();
        }
        else
        {
            // 던전 보스가 죽은 순간의 체력(0)을 마지막으로 한 번 표시합니다.
            if (showBoss && currentBoss != null)
                RefreshBossHealth();

            // 사망하거나 회수된 보스 참조 해제
            currentBoss = null;
            RefreshMonsterCount();
        }
    }
    private string GetStageTierText(StageTier tier)
    {
        switch (tier)
        {
            case StageTier.Normal:
                return "노멀";

            case StageTier.Heroic:
                return "영웅";

            case StageTier.Demigod:
                return "반신";

            case StageTier.Titan:
                return "타이탄";

            default:
                return tier.ToString();
        }
    }

    // 현재 몬스터 수 / 최대 몬스터 수 표시
    private void RefreshMonsterCount()
    {
        int count = myChar.CurrentMonsterCount;
        int maximum = myChar.MaxEnemyCnt;

        if (displayedMonsterCount == count &&
            displayedMaxEnemyCount == maximum)
        {
            return;
        }

        displayedMonsterCount = count;
        displayedMaxEnemyCount = maximum;

        if (stageCountSlider != null)
        {
            stageCountSlider.value = maximum > 0
                ? Mathf.Clamp01((float)count / maximum)
                : 0f;
        }

        if (stageCountText != null)
            stageCountText.text = $"{count} / {maximum}";
    }

    // 저장된 보스 참조에서 체력을 읽음 — 몬스터 검색 없음
    private void RefreshBossHealth()
    {
        double hp = System.Math.Max(0d, currentBoss.currentHp);
        double maximum = currentBoss.maxHp;

        if (displayedBossHp == hp &&
            displayedBossMaxHp == maximum)
        {
            return;
        }

        displayedBossHp = hp;
        displayedBossMaxHp = maximum;

        if (bossHealthSlider != null)
        {
            bossHealthSlider.value = maximum > 0d
                ? Mathf.Clamp01((float)(hp / maximum))
                : 0f;
        }

        // 체력이 커져도 읽기 쉽도록 골드와 같은 단위로 줄여서 표시합니다.
        if (bossHealthText != null)
            bossHealthText.text = $"{hp.ToCurrencyString()} / {maximum.ToCurrencyString()}";
    }

    // 보스 소환이 완료된 직후 한 번 호출
    public void RegisterBoss(MonsterController boss, float timeLimit)
    {
        currentBoss = boss;
        currentBossSpawnVersion = boss != null ? boss.SpawnVersion : 0;

        // 새 보스는 체력이 이전 보스와 같아도 다시 표시
        displayedBossHp = double.NaN;
        displayedBossMaxHp = double.NaN;

        bossTimeLimit = timeLimit;
        bossTime = timeLimit;

        bossTimerRunning = boss != null && boss.IsTargetable;

        if (bossTimerSlider != null)
        {
            bossTimerSlider.minValue = 0f;
            bossTimerSlider.maxValue = 1f;
            bossTimerSlider.wholeNumbers = false;
        }

        // 등장 직후 전체 시간과 가득 찬 타이머 표시
        RefreshBossTimer(bossTimerRunning ? bossTimeLimit : 0f);
    }
    private void UpdateBossTimer()
    {
        if (!bossTimerRunning)
            return;

        // 보스가 죽거나 회수됐거나 다른 생애로 재사용됐다면 종료
        // 이 경우에는 스테이지 후퇴를 실행하지 않음
        if (currentBoss == null || currentBoss.SpawnVersion != currentBossSpawnVersion || !currentBoss.IsTargetable)
        {
            bossTimerRunning = false;
            return;
        }

        bossTime = Mathf.Max(0f, bossTime - Time.deltaTime);

        RefreshBossTimer(bossTime);

        if (bossTime > 0f)
            return;

        // 후퇴 처리가 여러 번 실행되지 않도록 먼저 종료
        bossTimerRunning = false;

        if (spawnManager == null)
        {
            Debug.LogError("UiManager의 SpawnManager 참조를 연결해주세요.", this);
            return;
        }

        // 시간 초과 시점에 살아 있는 보스 정보를 전달
        spawnManager.HandleBossTimeout(currentBoss, currentBossSpawnVersion);

        currentBoss = null;
    }
    private void OfflineUISet()
    {
        // 최대 누적 시간이 적용된 초 단위 시간과 보상
        offlineRewardManager.GetRewardPreview(out int seconds, out int gold, out int orihalcon);

        bool canClaim = seconds >= 300;

        var Alert_Dot = OfflineRewardBtn.transform.Find("Alert_Dot").gameObject;
        Alert_Dot.SetActive(canClaim);

        if (!OfflineReward_Panel.activeSelf)
            return;

        var OfflineReward = OfflineReward_Panel.transform.Find("OfflineReward");
        //상단 ui관련 부분
        var Top = OfflineReward.Find("Top");
        var OfflineReward_Text = Top.Find("OfflineReward_Text").GetComponent<TMP_Text>();
        var OfflineTime_Text = Top.Find("OfflineTime_Text").GetComponent<TMP_Text>();
        var Coin_Text = Top.Find("Coin").GetComponentInChildren<TMP_Text>();
        var Orihalcon = Top.Find("Orihalcon").GetComponentInChildren<TMP_Text>();
        //하단 ui 관련부분
        var Reward_Btn = OfflineReward.Find("Reward_Btn");
        var NoneReward_Btn = OfflineReward.Find("NoneReward_Btn");
        var Reward_Btn_Alert = Reward_Btn.Find("Alert_Dot").gameObject;
        var Reward_Btn_Text = Reward_Btn.GetComponentInChildren<TMP_Text>();
        var Reward_Coin_Text = OfflineReward.Find("Coin").GetComponentInChildren<TMP_Text>();
        var Reward_Orehalcon_Text = OfflineReward.Find("Orihalcon").GetComponentInChildren<TMP_Text>();

        Reward_Btn_Alert.SetActive(canClaim);

        Reward_Btn.gameObject.SetActive(canClaim);
        NoneReward_Btn.gameObject.SetActive(!canClaim);

        var visibleRewardBtn = canClaim ? Reward_Btn : NoneReward_Btn;
        visibleRewardBtn.GetComponentInChildren<TMP_Text>().text = myChar.GetLocalizedText(153);

        OfflineReward_Text.text = myChar.GetLocalizedText(150);

        int hours = seconds / 3600;
        int minutes = seconds / 60 % 60;
        int remainingSeconds = seconds % 60;
        string durationText;

        if (hours > 0)
        {
            durationText = string.Format(myChar.GetLocalizedText(114), hours, minutes.ToString("00"));
        }
        else if (minutes > 0)
        {
            // 01분:05초
            durationText = string.Format(myChar.GetLocalizedText(115), minutes.ToString("00"), remainingSeconds.ToString("00"));
        }
        else
        {
            // 0초, 1초, 59초
            durationText = $"{remainingSeconds}{myChar.GetLocalizedText(154)}";
        }

        // 최대 보상시간을 계산
        double maxHours = System.Math.Max(0d, (double)myChar.OfflineRewardMaxHours + myChar.OfflineRewardBonusHours);
        // 계산된 최대보상시간을 초로변환
        int maxSeconds = (int)System.Math.Floor(maxHours * 3600d);

        // 현재 방치시간이 변환된 최대보상초보다 크다면 (최대)문구를 추가해줌
        if (maxSeconds > 0 && seconds >= maxSeconds)
            durationText += $" ({myChar.GetLocalizedText(152)})";
        // 수집시간 : h시 (최대) 표시 부분
        OfflineTime_Text.text = $"{myChar.GetLocalizedText(151)}: <color=green>{durationText}</color>";

        Coin_Text.text = $"1/{myChar.GetLocalizedText(154)}";
        Orihalcon.text = $"1/{myChar.GetLocalizedText(155)}";

        // 현재 받을 수 있는 보상
        Reward_Coin_Text.text = gold.ToCurrencyString();
        Reward_Orehalcon_Text.text = orihalcon.ToCurrencyString();

        Reward_Btn_Text.text = myChar.GetLocalizedText(153);
    }

    private void RefreshBossTimer(float remainingTime)
    {
        if (bossTimerSlider != null)
        {
            // 60초일 때 1, 0초일 때 0
            bossTimerSlider.value = remainingTime / bossTimeLimit;
        }

        // 59.8초는 60으로 표시하고, 0초가 되면 0으로 표시
        int seconds = Mathf.CeilToInt(remainingTime);

        if (displayedBossSeconds == seconds)
            return;

        displayedBossSeconds = seconds;

        BossTimerText.text = $"{seconds}{myChar.GetLocalizedText(154)}";
    }

    public void ClearBoss()
    {
        bossTimerRunning = false;
        currentBoss = null;
        currentBossSpawnVersion = 0;

        RefreshBossTimer(0f);
    }
    //단조로 뽑힌 아이템UI 관련 
    public void UIBasicSet()
    {
        bool isEquipBtn = myChar.ForgeEquipments.Count > 0;

        EquipBtn.SetActive(isEquipBtn);
        //SummonBtn.SetActive(!isEquipBtn);

        if (!EquipBtn.activeSelf) return;

        for (int i = 0; i < myChar.ForgeEquipments.Count; i++)
        {
            var forgeEquipment = myChar.ForgeEquipments[i];
            
            var EquipSlot = EquipBtn.transform.GetChild(i);
            var NomalArea = EquipSlot.GetChild(0);
            var Icon = EquipSlot.Find("Icon").GetComponent<Image>();
            var lv_Text = EquipSlot.Find("Text_Level").GetComponent<TMP_Text>();

            Icon.sprite = EquipmentIconSet(forgeEquipment);
            lv_Text.text = $"LV.{forgeEquipment.EquipmentLevel}";

            for (int j = 0; j < NomalArea.childCount; j++)
            {
                NomalArea.GetChild(j).gameObject.SetActive(false);
            }
            int grade = (int)forgeEquipment.Grade;
            NomalArea.GetChild(grade).gameObject.SetActive(true);
        }
    }

    //장착중인 장비 UI관련
    public void EquippedSlotSet(Equipment equipment)
    {
        GameObject selectSlot = null;
        Equipment currentEquipment = null;
        switch (equipment.SlotType)
        {
            case EquipmentSlotType.Wand:
            case EquipmentSlotType.Staff:
                selectSlot = WeaponSlot;
                currentEquipment = myChar.EquippedWeapon;
                break;
            case EquipmentSlotType.Chest:
                selectSlot = ChestSlot;
                currentEquipment = myChar.EquippedChest;
                break;
            case EquipmentSlotType.Helmet:
                selectSlot = HelmetSlot;
                currentEquipment = myChar.EquippedHelmet;
                break;
            case EquipmentSlotType.Amulet:
                selectSlot = AmuletSlot;
                currentEquipment = myChar.EquippedAmulet;
                break;
            case EquipmentSlotType.Ring:
                selectSlot = RingSlot;
                currentEquipment = myChar.EquippedRing;
                break;
            case EquipmentSlotType.Boots:
                selectSlot = BootsSlot;
                currentEquipment = myChar.EquippedBoots;
                break;
            case EquipmentSlotType.Belt:
                selectSlot = BeltSlot;
                currentEquipment = myChar.EquippedBelt;
                break;
            case EquipmentSlotType.Shield:
                selectSlot = ShieldSlot;
                currentEquipment = myChar.EquippedShield;
                break;
            case EquipmentSlotType.Wing:
                selectSlot = WingSlot;
                currentEquipment = myChar.EquippedWing;
                break;
        }

        var add = selectSlot.transform.Find("Add_1").gameObject;
        var equipSlot = selectSlot.transform.Find("EquipSlot").gameObject;
        var icon = equipSlot.transform.Find("Icon").GetComponent<Image>();
        var lv_Text = equipSlot.transform.Find("Text_Level").GetComponent<TMP_Text>();

        add.SetActive(currentEquipment.EquipmentIndex == -1);
        equipSlot.SetActive(currentEquipment.EquipmentIndex != -1);
        lv_Text.text = $"Lv.{currentEquipment.EquipmentLevel}";
        IconUISet(selectSlot.transform, currentEquipment, EquipmentIconSet(currentEquipment));

    }
    //착용장비 창을 누르면 장비 정보를 보여주기위함[Onclick]
    public void ShowEquippedEquipmentInfo(int SlotIndex)
    {
        Equipment equipment = null;
        switch (SlotIndex)
        {
            case 0:
                equipment = myChar.EquippedWeapon;
                break;
            case 1:
                equipment = myChar.EquippedHelmet;
                break;
            case 2:
                equipment = myChar.EquippedChest;
                break;
            case 3:
                equipment = myChar.EquippedBoots;
                break;
            case 4:
                equipment = myChar.EquippedRing;
                break;
            case 5:
                equipment = myChar.EquippedAmulet;
                break;
            case 6:
                equipment = myChar.EquippedBelt;
                break;
            case 7:
                equipment = myChar.EquippedShield;
                break;
            case 8:
                equipment = myChar.EquippedWing;
                break;
        }
        if (equipment.EquipmentIndex == -1) return;

        SummonEquipment.SetActive(true);

        var Popup_Unequipped = SummonEquipment.transform.Find("EquipmentPanel").Find("Popup_Unequipped");
        Popup_Unequipped.gameObject.SetActive(false);

        EquippedUiSet(equipment, null);

    }

    //장비 뽑기 버튼클릭했을때 Ui띄워주는 부분
    public void SummonUiSet()
    {
        int equipmentCount = myChar.ForgeEquipments.Count;

        bool hasEquipment = equipmentCount > 0;

        EquipBtn.SetActive(hasEquipment);

        int maxCount = EquipBtn.transform.childCount;

        for (int i = 0; i < maxCount; i++)
        {
            bool active = i < equipmentCount;
            EquipBtn.transform.GetChild(i).gameObject.SetActive(active);
        }

        if (!hasEquipment)
        {
            SummonEquipment.SetActive(false);
            return;
        }

        SummonEquipment.SetActive(true);

        Equipment selectEquipment = myChar.ForgeEquipments[equipmentCount - 1];

        Equipment equippedEquipment = GetEquippedEquipmentBySlot(selectEquipment.SlotType);

        if (equippedEquipment != null && equippedEquipment.EquipmentIndex == -1)
        {
            equippedEquipment = null;
        }

        UnEquippedUiSet(selectEquipment, equippedEquipment);
        SummonEquipmentSet();
    }

    //선택된장비 정보를 UI에 그려주는 부분
    public void SummonEquipmentSet()
    {
        // 단조 결과 장비가 없으면 실행 안 함
        if (myChar.ForgeEquipments == null || myChar.ForgeEquipments.Count <= 0)
            return;

        // 현재 유저에게 보여줄 장비 = 마지막으로 뽑힌 장비
        var selectEquipment = myChar.ForgeEquipments[myChar.ForgeEquipments.Count - 1];

        // 현재 뽑힌 장비와 같은 슬롯에 장착 중인 장비 가져오기
        Equipment equippedEquipment = GetEquippedEquipmentBySlot(selectEquipment.SlotType);

        // 장착 중인 장비가 유효한 장비인지 체크
        bool usedEquipment = IsEquipmentValid(equippedEquipment);

        // 착용 중인 장비 팝업
        var popupEquipped = SummonEquipment.transform.Find("EquipmentPanel").Find("Popup_Equipped");

        // 장착 중인 장비가 있으면 켜고, 없으면 끔
        popupEquipped.gameObject.SetActive(usedEquipment);

        // 장착 중인 장비가 있으면 Popup_Equipped UI에 데이터 표시
        if (usedEquipment)
        {
            EquippedUiSet(equippedEquipment, selectEquipment);
        }
        
    }

    // 현재 뽑힌 장비 SlotType 기준으로 같은 부위의 착용 장비 가져오기
    private Equipment GetEquippedEquipmentBySlot(EquipmentSlotType slotType)
    {
        switch (slotType)
        {
            case EquipmentSlotType.Wand:
            case EquipmentSlotType.Staff:
                return myChar.EquippedWeapon;

            case EquipmentSlotType.Chest:
                return myChar.EquippedChest;

            case EquipmentSlotType.Helmet:
                return myChar.EquippedHelmet;

            case EquipmentSlotType.Amulet:
                return myChar.EquippedAmulet;

            case EquipmentSlotType.Ring:
                return myChar.EquippedRing;

            case EquipmentSlotType.Boots:
                return myChar.EquippedBoots;

            case EquipmentSlotType.Belt:
                return myChar.EquippedBelt;

            case EquipmentSlotType.Shield:
                return myChar.EquippedShield;

            case EquipmentSlotType.Wing:
                return myChar.EquippedWing;

            default:
                return null;
        }
    }

    // 장착 장비가 실제 유효한 장비인지 체크
    private bool IsEquipmentValid(Equipment equipment)
    {
        return equipment != null && equipment.IsValid();
    }

    // 착용 중인 장비 UI창에 보여주는 부분[장착중]
    private void EquippedUiSet(Equipment currentEquipment, Equipment newEquipment)
    {
        var popupEquipped = SummonEquipment.transform.Find("EquipmentPanel").Find("Popup_Equipped");

        var gradeTitle = popupEquipped.Find("Grade_Title");
        var title_Text = gradeTitle.GetComponentInChildren<TMP_Text>();

        var icon = popupEquipped.Find("Icon");
        var itemName_Text = popupEquipped.Find("Text_ItemName").GetComponent<TMP_Text>();

        var group_Buff = popupEquipped.Find("Group_Buff");

        var gearStats_Text = popupEquipped.Find("Text_GearStats").GetComponent<TMP_Text>();
        var usedTitle_Text = popupEquipped.Find("UsedTitle").GetComponentInChildren<TMP_Text>();

        TitleGradeColorSet(gradeTitle, currentEquipment.Grade);
        IconUISet(icon, currentEquipment, EquipmentIconSet(currentEquipment));

        title_Text.text = currentEquipment.Grade.ToString();
        itemName_Text.text = GetForgeEquipmentName(currentEquipment.SlotType, currentEquipment.EquipmentIndex);
        gearStats_Text.text = myChar.GetLocalizedText(16);
        usedTitle_Text.text = myChar.GetLocalizedText(17);
        EquipmentOption(group_Buff, currentEquipment, newEquipment);
    }

    //비착용중인 장비 UI창에 보여주는 부분[장비뽑기]
    public void UnEquippedUiSet(Equipment currentEquipment, Equipment newEquipment)
    {
        var popupUnequipped = SummonEquipment.transform.Find("EquipmentPanel").Find("Popup_Unequipped");

        var gradeTitle = popupUnequipped.Find("Grade_Title");
        var title_Text = gradeTitle.GetComponentInChildren<TMP_Text>();

        var icon = popupUnequipped.Find("Icon");
        var itemName_Text = popupUnequipped.Find("Text_ItemName").GetComponent<TMP_Text>();

        var group_Buff = popupUnequipped.Find("Group_Buff");

        var gearStats_Text = popupUnequipped.Find("Text_GearStats").GetComponent<TMP_Text>();

        popupUnequipped.gameObject.SetActive(true);

        TitleGradeColorSet(gradeTitle, currentEquipment.Grade);
        IconUISet(icon, currentEquipment, EquipmentIconSet(currentEquipment));

        title_Text.text = currentEquipment.Grade.ToString();
        itemName_Text.text = GetForgeEquipmentName(currentEquipment.SlotType, currentEquipment.EquipmentIndex);
        gearStats_Text.text = myChar.GetLocalizedText(16);
        //equipment는 뽑힌 아이템
        EquipmentOption(group_Buff, currentEquipment, newEquipment);
    }
    private void EquipmentOption(Transform group_Buff, Equipment currentEquipment, Equipment newEquipment)
    {
        for (int i = 0; i < group_Buff.childCount; i++)
        {
            Transform buffSlot = group_Buff.GetChild(i);

            var optionName = buffSlot.Find("Text_Buff").GetComponent<TMP_Text>();
            var optionValue = buffSlot.Find("Text_Value").GetComponent<TMP_Text>();
            var arrow = buffSlot.Find("Arrow");

            if (i == 0)
            {
                switch (currentEquipment.MainStatusType)
                {
                    case EquipmentStatusType.Attack:
                        optionName.text = "공격력";
                        break;
                    //case EquipmentStatusType.Defense:
                    //    optionName.text = "방어력";
                    //    break;
                    //case EquipmentStatusType.Hp:
                    //    optionName.text = "체력";
                    //    break;
                }
                optionValue.text = $"{currentEquipment.MainStatusValue.ToCurrencyString()}";
                
                arrow.gameObject.SetActive(false);

                if (newEquipment != null && currentEquipment.MainStatusType == newEquipment.MainStatusType)
                {
                    SetCompareArrow(arrow, currentEquipment.MainStatusValue, newEquipment.MainStatusValue);
                }
                else
                {
                    arrow.gameObject.SetActive(false);
                }
            }
            else
            {
                int optionIndex = i - 1;

                if (currentEquipment.Options != null && optionIndex < currentEquipment.Options.Count)
                {
                    buffSlot.gameObject.SetActive(true);

                    EquipmentOption option = currentEquipment.Options[optionIndex];

                    EquipmentOption compareOption = FindEquipmentOption(newEquipment, option.OptionType);
                    optionName.text = GetOptionName(option.OptionType);
                    // 다중 공격 횟수와 방어력은 숫자만 표시하고, 나머지 추가 옵션에는 %를 붙입니다.
                    if (option.OptionType == EquipmentOptionType.MultiShot || option.OptionType == EquipmentOptionType.Defense)
                    {
                        optionValue.text = $"{option.Value}";
                    }
                    else
                    {
                        optionValue.text = $"{option.Value} %";
                    }
                    arrow.gameObject.SetActive(false);

                    // 비교할 동일 옵션이 있는지 확인
                    if (compareOption != null)
                    {
                        SetCompareArrow(arrow, option.Value, compareOption.Value);
                    }
                    else
                    {
                        arrow.gameObject.SetActive(false);
                    }
                }               
                else
                {
                    buffSlot.gameObject.SetActive(false);
                }
            }
        }
    }



    private void SetCompareArrow(Transform arrow, double currentValue, double compareValue)
    {
        if (currentValue == compareValue)
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        arrow.gameObject.SetActive(true);

        bool isHigher = currentValue > compareValue;

        var arrowImage = arrow.GetComponent<Image>();

        arrowImage.color = isHigher ? optionUpColor : optionDownColor;

        Vector3 scale = arrow.localScale;
        scale.y = isHigher ? 1f : -1f;
        arrow.localScale = scale;
    }

    private EquipmentOption FindEquipmentOption(Equipment equipment, EquipmentOptionType optionType)
    {
        if (equipment == null ||
            equipment.Options == null)
        {
            return null;
        }

        return equipment.Options.Find(
            option => option.OptionType == optionType
        );
    }

    // 추가 옵션 종류를 장비 UI에 표시할 이름으로 변환합니다.
    private string GetOptionName(EquipmentOptionType optionType)
    {
        switch (optionType)
        {
            case EquipmentOptionType.CriticalRate:
                return myChar.GetLocalizedText(20);
            case EquipmentOptionType.CriticalDamage:
                return myChar.GetLocalizedText(21);
            case EquipmentOptionType.BlockRate:
                return myChar.GetLocalizedText(22);
            case EquipmentOptionType.DoubleAttack:
                return myChar.GetLocalizedText(23);
            case EquipmentOptionType.Damage:
                return myChar.GetLocalizedText(24);
            case EquipmentOptionType.ASPD:
                return myChar.GetLocalizedText(25);
            case EquipmentOptionType.SkillCoolTime:
                return myChar.GetLocalizedText(26);
            case EquipmentOptionType.SkillDamage:
                return myChar.GetLocalizedText(27);
            case EquipmentOptionType.MultiShot:
                return myChar.GetLocalizedText(28);
            case EquipmentOptionType.MultiShotRate:
                return myChar.GetLocalizedText(29);
            case EquipmentOptionType.StunRate:
                return myChar.GetLocalizedText(30);
            case EquipmentOptionType.Defense:
                return myChar.GetLocalizedText(31);
            case EquipmentOptionType.BasicDamage:
                return myChar.GetLocalizedText(32);
            default:
                return "";
        }
    }

    //장비SummonEquipment 창이 열릴때 선택된 장비의 Title의 배경 옵션색상 변경해주는 부분
    private void TitleGradeColorSet(Transform title, EquipmentGrade grade)
    {
        var bg = title.Find("Bg").GetComponent<Image>();
        var deco = title.Find("Deco").GetComponent<Image>();

        bg.color = bgColor[(int)grade];
        deco.color = highLight1Color[(int)grade];
    }
    private void IconUISet(Transform icon, Equipment ownedEquipment, Sprite iconSprite)
    {
        var equipSlot = icon.Find("EquipSlot");
        var nomalArea = equipSlot.GetChild(0);

        var equipmentIcon = equipSlot.Find("Icon").GetComponent<Image>();
        var lvText = equipSlot.Find("Text_Level").GetComponent<TMP_Text>();

        for (int i = 0; i <= nomalArea.childCount - 1; i++) 
        {
            nomalArea.GetChild(i).gameObject.SetActive(false);
        }
        nomalArea.GetChild((int)ownedEquipment.Grade).gameObject.SetActive(true);

        equipmentIcon.sprite = iconSprite;
        
        lvText.text = $"LV.{ownedEquipment.EquipmentLevel}";
    }

    private Sprite EquipmentIconSet(Equipment equipment)
    {
        Sprite equipmentIcon = null;
        switch (equipment.SlotType)
        {
            case EquipmentSlotType.Wand:
                return equipmentIcon = wandIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Staff:
                return equipmentIcon = staffIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Chest:
                return equipmentIcon = chestIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Helmet:
                return equipmentIcon = helmetIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Amulet:
                return equipmentIcon = amuletIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Ring:
                return equipmentIcon = ringIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Boots:
                return equipmentIcon = bootsIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Belt:
                return equipmentIcon = beltIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Shield:
                return equipmentIcon = shieldIcon[equipment.EquipmentIndex];
            case EquipmentSlotType.Wing:
                return equipmentIcon = WingIcon[equipment.EquipmentIndex];
            default:
                return equipmentIcon;
        }
    }
    //장비 판매 가격을 보여주는 부분
    public void ShowSellPrice(int price)
    {
        if (Sell_Text == null || SellStartPoint == null)
            return;

        // 연속 판매 시 이전 연출을 종료하고 최신 금액으로 재시작
        sellSequence?.Kill();

        Sell_Text.text = $"+{price.ToCurrencyString()}";
        Sell_Text.gameObject.SetActive(true);
        Sell_Text.alpha = 1f;

        // 시작 지점의 월드 좌표 사용
        sellTextRect.position = SellStartPoint.position;

        sellSequence = DOTween.Sequence();

        // 화면 밖에서 원래 위치로 진입
        sellSequence.Append(
            sellTextRect.DOAnchorPos(sellTargetPosition, 0.35f)
                .SetEase(Ease.OutCubic)
        );

        // 판매 금액을 잠시 표시
        sellSequence.AppendInterval(0.7f);

        // 서서히 투명해지며 사라짐
        sellSequence.Append(
            DOTween.To(
                () => Sell_Text.alpha,
                alpha => Sell_Text.alpha = alpha,
                0f,
                0.25f
            )
        );

        sellSequence.OnComplete(() =>
        {
            Sell_Text.gameObject.SetActive(false);
        });
    }

    private void SetRewardButtonState(Image background, GameObject light, GameObject highlight, bool canClaim)
    {
        background.color = canClaim
            ? new Color32(91, 176, 240, 255)   // 활성 색상
            : new Color32(109, 109, 109, 255); // 비활성 색상

        light.SetActive(canClaim);
        highlight.SetActive(canClaim);
    }


    // 뒤끝과 동기화한 시각을 저장값과 같은 UTC 밀리초 단위로 가져옵니다.
    private long GetForgeNowUtcMs()
    {
        return new System.DateTimeOffset(myChar.GetCurrentServerTime(), System.TimeSpan.Zero).ToUnixTimeMilliseconds();
    }

    // 등급업그레이드 버튼
    public void OnClickForgeUpgrade()
    {
        if (IsForgeUpgrading || nextForgeUpgrade == null ||
            myChar.CurrentUpgradeForgeCnt >= nextForgeUpgrade.UpgradeCnt ||
            myChar.Gold < nextForgeUpgrade.Cost)
            return;

        myChar.Gold -= nextForgeUpgrade.Cost;
        myChar.CurrentUpgradeForgeCnt++;
        RefreshForgeUpgradeUI();
    }
    // 업그레이드동안 남은시간체크
    public void OnClickForgeTierUpgrade()
    {
        if (IsForgeUpgrading || nextForgeUpgrade == null ||
            myChar.CurrentUpgradeForgeCnt != nextForgeUpgrade.UpgradeCnt)
            return;

        long now = GetForgeNowUtcMs();

        // 뒤끝 시간 동기화 전에는 시작 시각을 기록할 수 없습니다.
        if (now <= 0)
            return;

        myChar.ForgeUpgradeStartedAtUtcMs = now;
        displayedForgeSeconds = -1;

        RefreshForgeUpgradeUI();
        UpdateForgeUpgrade();
    }

    // 남은 시간을 모두 단축하는 데 필요한 보석 수를 계산합니다.
    private int GetForgeSkipCost(double remaining)
    {
        return (int)System.Math.Ceiling(remaining / ForgeSecondsPerGem);
    }

    private double GetForgeRemainingSeconds(long now)
    {
        return nextForgeUpgrade.Time -
               (now - myChar.ForgeUpgradeStartedAtUtcMs) / 1000.0;
    }

    // 보석으로 남은 시간을 끝냅니다. 등급은 완료 버튼을 눌렀을 때 올립니다.
    public void OnClickSkipForgeUpgrade()
    {
        if (!IsForgeUpgrading || nextForgeUpgrade == null)
            return;

        long now = GetForgeNowUtcMs();
        if (now <= 0)
            return;

        double remaining = GetForgeRemainingSeconds(now);
        if (remaining <= 0)
            return;

        int cost = GetForgeSkipCost(remaining);
        if (myChar.Gem < cost)
            return;

        myChar.Gem -= cost;

        // 시작 시각을 당겨 기존 저장값만으로 완료 대기 상태를 표현합니다.
        myChar.ForgeUpgradeStartedAtUtcMs =
            now - (long)System.Math.Ceiling(nextForgeUpgrade.Time * 1000.0);
        UpdateForgeUpgrade();
    }

    // 시간이 끝난 강화를 확정하고 실제 장비 뽑기 확률을 갱신합니다.
    public void OnClickForgeUpgradeComplete()
    {
        if (!IsForgeUpgrading || nextForgeUpgrade == null ||
            GetForgeRemainingSeconds(GetForgeNowUtcMs()) > 0)
            return;

        myChar.ForgeLevel = nextForgeUpgrade.Index;
        myChar.CurrentUpgradeForgeCnt = 0;
        myChar.ForgeUpgradeStartedAtUtcMs = 0;

        GameManager.Instance.RefreshEquipmentGradeProbabilities();
        RefreshForgeDropRate();
        PlayForgeGradeUpgradeEffect();
    }

    //***************************************************************************
    //**************************여기는 단조 등급업 관련****************************
    //***************************************************************************

    // 팝업을 열었을 때 저장된 시각으로 현재 강화 상태를 표시합니다.
    private void UpdateForgeUpgrade()
    {
        if (!IsForgeUpgrading)
        {
            RefreshForgeTierButton(-2);

            if (summonDropRate.activeInHierarchy)
                RefreshForgeUpgradeButtons();

            return;
        }

        long now = GetForgeNowUtcMs();
        if (now <= 0)
            return;

        // 시작 시각을 복원한 뒤 팝업을 열기 전에도 남은 시간을 계산합니다.
        if (nextForgeUpgrade == null)
            nextForgeUpgrade = myChar.UpgradeDataMgr.GetTemplate(myChar.ForgeLevel + 1);

        double remaining = GetForgeRemainingSeconds(now);
        bool isComplete = remaining <= 0;
        int seconds = isComplete ? 0 : (int)System.Math.Ceiling(remaining);

        RefreshForgeTierButton(seconds);

        if (!summonDropRate.activeInHierarchy)
            return;

        int skipCost = isComplete ? 0 : GetForgeSkipCost(remaining);
        bool canSkip = !isComplete && myChar.Gem >= skipCost;

        SetForgeButtonActive(skipUpgradeBtn, canSkip);
        SetForgeButtonActive(noneSkipUpgradeBtn, !isComplete && !canSkip);
        SetForgeButtonActive(forgeUpgradeCompleteBtn, isComplete);

        // 완료 버튼을 누르기 전까지 진행 바를 채운 상태로 유지합니다.
        if (isComplete)
        {
            forgeTimerSlider.SetValueWithoutNotify(1f);
            return;
        }

        if (displayedForgeSkipCost != skipCost)
        {
            displayedForgeSkipCost = skipCost;

            string costText = skipCost.ToCurrencyString();
            skipUpgradeCostText.text = costText;
            noneSkipUpgradeCostText.text = costText;
        }

        float progress = 1f - (float)(remaining / nextForgeUpgrade.Time);
        forgeTimerSlider.SetValueWithoutNotify(Mathf.Clamp01(progress));
    }

    // ForgeTier_Btn을 눌렀을 때 최신 확률을 채우고 팝업을 엽니다.
    public void OpenForgeDropRate()
    {
        RefreshForgeDropRate();
        summonDropRate.SetActive(true);
        UpdateForgeUpgrade();
    }

    public void RefreshForgeDropRate()
    {
        int level = myChar.ForgeLevel;
        UpgradeTemplate current = myChar.UpgradeDataMgr.GetTemplate(level);
        nextForgeUpgrade = myChar.UpgradeDataMgr.GetTemplate(level + 1);
        var Title_Text = summonDropRate.transform.Find("Popup").Find("Title").GetComponentInChildren<TMP_Text>();
        var info_text = summonDropRate.transform.Find("Popup").Find("Info_Text").GetComponent<TMP_Text>();
        var Text_Level = forgeCurrentLevelText.transform.parent.Find("Text_Level").GetComponent<TMP_Text>();

        Title_Text.text = myChar.GetLocalizedText(116);
        Text_Level.text = myChar.GetLocalizedText(104);
        forgeCurrentLevelText.text = $"{myChar.GetLocalizedText(104)} Lv.{level}";

        // 마지막 레벨은 다음 레벨 데이터가 없습니다.
        forgeNextLevelText.text = nextForgeUpgrade == null ? myChar.GetLocalizedText(112) : $"{myChar.GetLocalizedText(105)} Lv.{level + 1}";

        float[] currentRates = GetForgeGradeRates(current);
        float[] nextRates = nextForgeUpgrade == null ? null : GetForgeGradeRates(nextForgeUpgrade);

        for (int i = 0; i < currentRates.Length; i++)
        {
            Transform row = forgeGradeGroup.Find(((EquipmentGrade)i).ToString());

            row.Find("Text_Grade").GetComponent<TMP_Text>().text = myChar.GetLocalizedText(i);

            row.Find("Text_Value").GetComponent<TMP_Text>().text = $"{currentRates[i]:0.00}%";

            row.Find("Text_NextValue").GetComponent<TMP_Text>().text = nextRates == null ? "—" : $"{nextRates[i]:0.00}%";
        }
        info_text.text = myChar.GetLocalizedText(106);
        RefreshForgeUpgradeUI();
    }

    // 장비 목록의 버튼에 상세 팝업 열기를 한 번만 연결합니다.
    private void BindForgeEquipmentInfoButtons()
    {
        var content = summonEquipmentList.GetComponentInChildren<ScrollRect>(true).content;

        foreach (Transform section in content)
        {
            // Common, Magic 등의 섹션 이름으로 장비 등급을 가져옵니다.
            if (!System.Enum.TryParse<EquipmentGrade>(section.name, out var grade))
                continue;

            var group = section.Find("Group_Grade");

            foreach (Transform item in group)
            {
                // Helmet_00 → Helmet, 0
                var parts = item.name.Split('_');
                if (parts.Length != 2 ||
                    !System.Enum.TryParse<EquipmentSlotType>(parts[0], out var slotType) ||
                    !int.TryParse(parts[1], out var equipmentIndex))
                    continue;

                var button = item.GetComponent<Button>();
                var itemImage = item.Find("Image").GetComponent<Image>();

                button.onClick.AddListener(() => OpenForgeEquipmentInfo(slotType, equipmentIndex, grade, itemImage.sprite));
            }
        }
    }

    private void OpenForgeEquipmentInfo(EquipmentSlotType slotType, int equipmentIndex, EquipmentGrade grade, Sprite sprite)
    {
        var popup = Summon_Equipment_Info.transform.Find("Popup");
        var header = popup.Find("EquipmentHeader");
        var nameText = header.Find("Text_EquipmentName").GetComponent<TMP_Text>();
        var mainOptionText = header.Find("Text_MainOption").GetComponent<TMP_Text>();
        var optionPanel = popup.Find("OptionPanel");

        // 현재 언어로 등급명을 표시하고, 이름 전체에 등급 색상을 적용합니다.
        var gradeIndex = (int)grade;
        var gradeName = myChar.GetLocalizedText(gradeIndex);
        var equipmentName = GetForgeEquipmentName(slotType, equipmentIndex);

        nameText.text = $"[{gradeName}] {equipmentName}";
        nameText.color = bgColor[gradeIndex];

        // 실제 제작에 사용하는 계산식에 장비 레벨 1을 넘겨 기본 공격력을 표시합니다.
        var attack = ForgeManager.Instance.GetMainStatusValue(slotType, grade, 1);
        mainOptionText.text = $"{myChar.GetLocalizedText(24)} {attack.ToCurrencyString()}";

        // 목록에서 클릭한 이미지와 팝업에 준비된 등급별 프레임을 사용합니다.
        var equipSlot = header.Find("Icon/EquipSlot");
        equipSlot.Find("Icon").GetComponent<Image>().sprite = sprite;

        var frames = equipSlot.Find("NormalArea");
        var frameName = $"ItemFrame_{grade}";
        foreach (Transform frame in frames)
            frame.gameObject.SetActive(frame.name == frameName);

        int optionCount = ForgeManager.Instance.GetOptionCountByGrade(grade);

        // 추가 옵션이 붙는 등급만 옵션 목록을 보여줍니다.
        optionPanel.gameObject.SetActive(optionCount > 0);

        if (optionCount > 0)
        {
            var countText = optionPanel.Find("Text_OptionCount").GetComponent<TMP_Text>();
            countText.text = string.Format(myChar.GetLocalizedText(120), optionCount);

            // 씬에 미리 배치한 13줄에 위에서부터 옵션명과 표시 범위를 입력합니다.
            var optionList = optionPanel.Find("OptionList");

            SetForgeOptionText(optionList.GetChild(0), EquipmentOptionType.CriticalRate, "1~12%");
            SetForgeOptionText(optionList.GetChild(1), EquipmentOptionType.CriticalDamage, "1~80%");
            SetForgeOptionText(optionList.GetChild(2), EquipmentOptionType.BlockRate, "1~5%");
            SetForgeOptionText(optionList.GetChild(3), EquipmentOptionType.DoubleAttack, "1~20%");
            SetForgeOptionText(optionList.GetChild(4), EquipmentOptionType.Damage, "1~15%");
            SetForgeOptionText(optionList.GetChild(5), EquipmentOptionType.ASPD, "1~40%");
            SetForgeOptionText(optionList.GetChild(6), EquipmentOptionType.SkillCoolTime, "1~7%");
            SetForgeOptionText(optionList.GetChild(7), EquipmentOptionType.SkillDamage, "1~30%");
            SetForgeOptionText(optionList.GetChild(8), EquipmentOptionType.MultiShot, "1~4");
            SetForgeOptionText(optionList.GetChild(9), EquipmentOptionType.MultiShotRate, "1~20%");
            SetForgeOptionText(optionList.GetChild(10), EquipmentOptionType.StunRate, "1~5%");
            SetForgeOptionText(optionList.GetChild(11), EquipmentOptionType.Defense, "10~130");
            SetForgeOptionText(optionList.GetChild(12), EquipmentOptionType.BasicDamage, "1~80%");
        }

        // 팝업의 기존 Layout Group과 Content Size Fitter가 높이를 다시 계산합니다.
        popup.Find("OptionPanel").gameObject.SetActive(grade >= EquipmentGrade.Heroic);

        Summon_Equipment_Info.SetActive(true);

        // 옵션 패널이 켜지거나 꺼진 상태에 맞춰 팝업 높이를 갱신합니다.
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)popup);
    }

    // 옵션 한 줄에 이름과 수치 범위를 표시합니다.
    private void SetForgeOptionText(Transform row, EquipmentOptionType optionType, string range)
    {
        var nameText = row.Find("Text_OptionName").GetComponent<TMP_Text>();
        var rangeText = row.Find("Text_Range").GetComponent<TMP_Text>();

        nameText.text = GetOptionName(optionType);
        rangeText.text =$"{range}";
    }
    private string GetForgeEquipmentName(EquipmentSlotType slotType, int equipmentIndex)
    {
        // 장비 정보 시트의 일반 장비 번역 인덱스 대역입니다.
        int startIndex = slotType switch
        {
            EquipmentSlotType.Staff => 1000,
            EquipmentSlotType.Wand => 1100,
            EquipmentSlotType.Chest => 1200,
            EquipmentSlotType.Helmet => 1300,
            EquipmentSlotType.Boots => 1400,
            EquipmentSlotType.Belt => 1500,
            EquipmentSlotType.Shield => 1600,
            EquipmentSlotType.Amulet => 1700,
            EquipmentSlotType.Ring => 1800,
            _ => -1
        };

        if (startIndex >= 0)
        {
            var textIndex = startIndex + equipmentIndex;
            var name = myChar.GetLocalizedText(textIndex);

            if (!string.IsNullOrEmpty(name))
                return name;

            // 현재 언어의 번역이 비어 있으면 한국어 장비명을 사용합니다.
            var template = myChar.TextDataMgr.GetTemplate(textIndex);
            if (template != null && !string.IsNullOrEmpty(template.Content[0]))
                return template.Content[0];
        }

        return string.Empty;
    }

    // CSV의 확률을 EquipmentGrade 순서에 맞춰 가져옵니다.
    private float[] GetForgeGradeRates(UpgradeTemplate data)
    {
        return new float[]
        {
            data.Common, data.Magic, data.Rare, data.Heroic, data.Legendary,
            data.Unique, data.Mythic, data.Ancient, data.Abyssal, data.Genesis
        };
    }

    // 포지Info의 두 버튼의 문구와 비용을 채우고, 필요한 만큼 진행 칸을 표시합니다.
    private void RefreshForgeUpgradeUI()
    {
        int requiredCount = nextForgeUpgrade == null ? 0 : nextForgeUpgrade.UpgradeCnt;
        int completedCount = myChar.CurrentUpgradeForgeCnt;

        string costText = nextForgeUpgrade == null
            ? "—"
            : nextForgeUpgrade.Cost.ToCurrencyString();

        SetForgeUpgradeButtonText(upgradeBtn, costText);
        SetForgeUpgradeButtonText(noneUpgradeBtn, costText);
        SetForgeUpgradeButtonLabel(tierUpgradeBtn, 109);
        SetForgeUpgradeButtonLabel(skipUpgradeBtn, 119);
        SetForgeUpgradeButtonLabel(noneSkipUpgradeBtn, 119);
        SetForgeUpgradeButtonLabel(forgeUpgradeCompleteBtn, 110);

        bool isUpgrading = IsForgeUpgrading;

        for (int i = 0; i < upgradeSlidePanel.childCount; i++)
        {
            Transform slot = upgradeSlidePanel.GetChild(i);

            // 강화 전에는 필요한 칸을, 강화 중에는 첫 번째 슬라이더만 표시합니다.
            bool showSlot = isUpgrading ? i == 0 : i < requiredCount;

            slot.gameObject.SetActive(showSlot);

            if (showSlot && !isUpgrading)
            {
                slot.GetComponent<Slider>().SetValueWithoutNotify(i < completedCount ? 1f : 0f);
            }
        }

        forgeTimeText.gameObject.SetActive(isUpgrading);

        RefreshForgeUpgradeButtons();
    }
    private void SetForgeUpgradeButtonText(GameObject button, string costText)
    {
        SetForgeUpgradeButtonLabel(button, 108);
        button.transform.Find("Cost/Cost_Text").GetComponent<TMP_Text>().text = costText;
    }

    private void SetForgeUpgradeButtonLabel(GameObject button, int textId)
    {
        var label = button.transform.Find("Upgrade_Text").GetComponent<TMP_Text>();
        label.text = myChar.GetLocalizedText(textId);
    }

    // 팝업이 열려 있는 동안 강화 가능 여부를 확인합니다.
    private void RefreshForgeUpgradeButtons()
    {
        bool canFill = !IsForgeUpgrading &&
                   nextForgeUpgrade != null &&
                   myChar.CurrentUpgradeForgeCnt < nextForgeUpgrade.UpgradeCnt;

        bool showUpgrade = canFill && myChar.Gold >= nextForgeUpgrade.Cost;
        bool showNoneUpgrade = canFill && !showUpgrade;

        // 모든 칸을 채우면 비용 버튼 대신 등급 강화 버튼을 표시합니다.
        bool showTierUpgrade = !IsForgeUpgrading && nextForgeUpgrade != null &&
                               myChar.CurrentUpgradeForgeCnt == nextForgeUpgrade.UpgradeCnt;

        if (upgradeBtn.activeSelf != showUpgrade)
            upgradeBtn.SetActive(showUpgrade);

        if (noneUpgradeBtn.activeSelf != showNoneUpgrade)
            noneUpgradeBtn.SetActive(showNoneUpgrade);

        if (tierUpgradeBtn.activeSelf != showTierUpgrade)
            tierUpgradeBtn.SetActive(showTierUpgrade);

        if (!IsForgeUpgrading)
        {
            SetForgeButtonActive(skipUpgradeBtn, false);
            SetForgeButtonActive(noneSkipUpgradeBtn, false);
            SetForgeButtonActive(forgeUpgradeCompleteBtn, false);
        }
    }

    private void SetForgeButtonActive(GameObject button, bool show)
    {
        if (button.activeSelf != show)
            button.SetActive(show);
    }

    private Sequence forgeGradeUpgradeSequence;

    // 등급 행을 위에서부터 차례로 키웠다가 원래 크기로 되돌립니다.
    private void PlayForgeGradeUpgradeEffect()
    {
        // 이전 연출이 남아 있다면 원래 크기로 복구한 뒤 다시 시작합니다.
        forgeGradeUpgradeSequence?.Complete();
        forgeGradeUpgradeSequence = DOTween.Sequence();

        for (int i = 0; i < forgeGradeGroup.childCount; i++)
        {
            Transform row = forgeGradeGroup.GetChild(i);
            Vector3 originalScale = row.localScale;

            Sequence rowEffect = DOTween.Sequence()
                .Append(row.DOScale(originalScale * 1.06f, 0.08f)
                    .SetEase(Ease.OutQuad))
                .Append(row.DOScale(originalScale, 0.12f)
                    .SetEase(Ease.InOutQuad));

            // 각 행의 시작 시점을 0.1초씩 늦춥니다.
            forgeGradeUpgradeSequence.Insert(i * 0.05f, rowEffect);
        }
        soundManager.PlaySfx(0);
    }

    // 장비 목록을 열 때 현재 단조 레벨의 확률 (버튼)
    public void OpenForgeEquipmentList()
    {
        RefreshForgeEquipmentList();
        SetForgeEquipmentListVisible(true);
    }
    //장비별 제작 확률 보여주는 부분
    private void RefreshForgeEquipmentList()
    {
        var template = myChar.UpgradeDataMgr.GetTemplate(myChar.ForgeLevel);
        var gradeRates = GetForgeGradeRates(template);
        var Title_Text = summonEquipmentList.transform.Find("Popup").Find("Title").GetComponentInChildren<TMP_Text>();
        var content = summonEquipmentList.GetComponentInChildren<ScrollRect>(true).content;
        var Info_Text = content.Find("Info_Text").GetComponent<TMP_Text>();

        Title_Text.text = myChar.GetLocalizedText(117);

        for (int i = 0; i < gradeRates.Length; i++)
        {
            var grade = (EquipmentGrade)i;
            var section = content.Find(grade.ToString());
            var equipmentGrid = section.Find("Group_Grade");

            // 등급 전체 확률을 표시합니다.
            double gradeRate = gradeRates[i];
            section.Find("Text_Panel/Tier_Text").GetComponent<TMP_Text>().text = myChar.GetLocalizedText(i); 
            section.Find("Text_Panel/Rate_Text").GetComponent<TMP_Text>().text = $"{gradeRate:0.00}%";
            // 같은 등급의 모든 장비에 동일한 확률을 표시합니다.
            double itemRate = gradeRate / equipmentGrid.childCount;
            string itemRateText = $"{itemRate:0.0000}%";

            foreach (Transform item in equipmentGrid)
            {
                item.Find("Text (TMP)").GetComponent<TMP_Text>().text = itemRateText;
            }
        }
        
        Info_Text.text = myChar.GetLocalizedText(118);
    }

    // 장비 상세창의 표시 상태와 클릭 가능 여부를 함께 변경합니다.
    public void SetForgeEquipmentListVisible(bool isOpen)
    {
        var group = summonEquipmentList.GetComponent<CanvasGroup>();

        group.alpha = isOpen ? 1f : 0f;
        group.interactable = isOpen;
        group.blocksRaycasts = isOpen;
        group.ignoreParentGroups = !isOpen;
    }

    // 마지막으로 표시한 언어와 단조 레벨을 기억합니다.
    private void ForgeUISet()
    {
        var grade_Text = forgeTierBtn.Find("Grade_Text").GetComponent<TMP_Text>();
        var lv_Text = forgeTierBtn.Find("Lv_Text").GetComponent<TMP_Text>();
        var autoBtn_Text = Auto_Btn.transform.Find("Text (TMP)").GetComponent<TMP_Text>();

        grade_Text.text = myChar.GetLocalizedText(101);
        lv_Text.text = $"{myChar.GetLocalizedText(15)} {myChar.ForgeLevel}";
        autoBtn_Text.text = myChar.GetLocalizedText(102);
    }

    // -2는 강화 대기, 0은 완료 버튼을 누르기 전, 양수는 남은 초입니다.
    // 기존 displayedForgeSeconds의 초기값 -1로 첫 화면 갱신을 보장합니다.
    private void RefreshForgeTierButton(int seconds)
    {
        // 표시할 상태나 초가 바뀐 경우에만 자식을 찾아 갱신합니다.
        if (displayedForgeSeconds == seconds)
            return;

        displayedForgeSeconds = seconds;

        var Grade_Text = forgeTierBtn.Find("Grade_Text").GetComponent<TMP_Text>();
        var lvText = forgeTierBtn.Find("Lv_Text").GetComponent<TMP_Text>();
        var timeText = forgeTierBtn.Find("Time_Text").GetComponent<TMP_Text>();
        var alertDot = forgeTierBtn.Find("Alert_Dot_01_Red").gameObject;

        SetForgeButtonActive(timeText.gameObject, seconds > 0);
        SetForgeButtonActive(alertDot, seconds == 0);

        if (seconds > 0)
        {
            // 팝업을 다시 열었을 때도 바로 최신 시간이 보이도록 함께 갱신합니다.
            string remainingText = FormatForgeRemainingTime(seconds);
            timeText.text = remainingText;
            forgeTimeText.text = remainingText;
        }
        else if (seconds == 0)
        {
            forgeTimeText.text = myChar.GetLocalizedText(111);
        }
    }

    // 상시 버튼과 팝업에서 같은 시간 형식을 사용합니다.
    private string FormatForgeRemainingTime(int seconds)
    {
        var time = System.TimeSpan.FromSeconds(seconds);

        // {0}, {1}에 시간 값을 순서대로 넣습니다.
        // 나중에 형식 문자열을 번역 CSV에서 가져옵니다.
        if (time.Days > 0)
            return string.Format(myChar.GetLocalizedText(113), time.Days, time.Hours);

        if (time.Hours > 0)
            return string.Format(myChar.GetLocalizedText(114), time.Hours, time.Minutes);

        return string.Format(myChar.GetLocalizedText(115), time.Minutes, time.Seconds);
    }

    //***************************************************************************
    //***************************************************************************
    //***************************************************************************
}

