using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스킬 화면의 목록과 스킬 정보, 소환 확률, 전체 스킬 목록 팝업을 관리합니다.
public class SkillPanelUI : MonoBehaviour
{
    private const int SkillsPerGrade = SkillSummonTemplate.SkillsPerGrade;
    private const string AlertName = "Alert_Dot_01_Red";

    [Header("스킬 화면")]
    [SerializeField] private Transform skillContent;        // 스킬 18개 목록
    [SerializeField] private Transform equipSlotGroup;      // 위쪽 장착 슬롯 3개
    [SerializeField] private TMP_Text skillBookText;       // 왼쪽 위 스킬북 보유 수량
    [SerializeField] private TMP_Text totalBonusText;
    [SerializeField] private Button enhanceAllButton;
    [SerializeField] private Button summonButton;
    [SerializeField] private GameObject skillTabAlert;      // 아래쪽 '스킬' 탭의 알림 점
    [SerializeField] private Button summonInfoButton;
    [SerializeField] private SummonLevelView summonLevelView;

    [Header("팝업")]
    [SerializeField] private GameObject skillInfoPopup;
    [SerializeField] private GameObject summonRatePopup;
    [SerializeField] private GameObject skillListPopup;
    [SerializeField] private GameObject summonResultPopup;  // 소환으로 뽑은 스킬 5개

    private class SkillItemUI
    {
        public GameObject normal, disabled, check, upgrade;
        public Transform alert;     // 스킬 정보 팝업의 아이콘에는 없습니다.
        public Image background, icon, disabledIcon;
        public TMP_Text levelText, countText;
        public Slider slider;

        public SkillItemUI(Transform root)
        {
            var frame = root.Find("SkillFrameArea/SkillFrame_01");
            normal = frame.Find("Normal").gameObject;
            disabled = frame.Find("Disabled").gameObject;
            background = frame.Find("Normal/Bg(Mask)").GetComponent<Image>();
            icon = frame.Find("Normal/Bg(Mask)/Skill").GetComponent<Image>();
            disabledIcon = frame.Find("Disabled/Bg(Mask)/Skill").GetComponent<Image>();
            levelText = root.Find("Text_Level").GetComponent<TMP_Text>();
            check = root.Find("Check").gameObject;
            alert = root.Find(AlertName);

            var upgradeArea = root.Find("Slider_Upgrade_01");
            slider = upgradeArea.Find("Slider_02_Yellow").GetComponent<Slider>();
            countText = upgradeArea.Find("Text (TMP)").GetComponent<TMP_Text>();
            upgrade = upgradeArea.Find("Upgrade").gameObject;
        }
    }

    private MyObject myChar;
    private SkillManager skillManager;
    private SkillItemUI[] skillItems;
    private Color enhanceAllColor, summonColor;
    private int displayedSkillBook;

    // 스킬 정보 팝업
    private SkillType selectedSkill = SkillType.None;
    private SkillItemUI infoItem;
    private TMP_Text infoNameText, infoDescText, infoValueText, infoPassiveText;
    private Button upgradeButton, equipButton, removeButton;
    private Color upgradeColor, equipColor;

    // 소환 확률 팝업. 화살표로 다른 레벨의 확률도 볼 수 있습니다.
    private int viewLevel = 1;
    private Transform rateGroup;
    private TMP_Text rateLevelText;
    private Button prevLevelButton, nextLevelButton;
    private SummonLevelView rateProgressView;

    private void Start()
    {
        myChar = MyObject.MyChar;
        skillManager = FindFirstObjectByType<SkillManager>();

        InitSkillItems();
        InitBottomButtons();
        InitSkillInfoPopup();
        InitSummonRatePopup();
        BindClose(skillListPopup);
        BindClose(summonResultPopup);

        ApplyFixedTexts();
        Refresh();
    }

    // 화면을 다시 열 때 그동안 쌓인 수량을 반영합니다. 첫 갱신은 Start에서 합니다.
    private void OnEnable()
    {
        if (skillItems == null)
            return;

        ApplyFixedTexts();
        Refresh();
    }

    // 화면이 열린 동안 스킬북이 늘거나 줄면 보유 수량, 소환 버튼, 알림을 갱신합니다.
    private void Update()
    {
        if (displayedSkillBook != myChar.SkillBook)
            RefreshBottomButtons();
    }

    #region 문구

    // 버프 스킬은 증가량을, 공격 스킬은 한 번 타격할 때의 피해량을 설명에 넣습니다.
    private string GetSkillDescription(SkillType type, double skillValue)
    {
        string description = myChar.GetLocalizedText(400 + (int)type);   // 400~417: 스킬 설명
        if (IsBuffSkill(type))
            return string.Format(description, skillValue.ToCurrencyString());

        // 잠깐 적용되는 마력 포션 효과는 빼고, 평소 공격력으로 계산합니다.
        double damage = myChar.TotalAttack * skillValue / 100d;

        // {1}은 내려찍을 때의 피해가 다른 화염고래 설명에서만 사용합니다.
        double landingDamage = damage * skillManager.FireWhaleLandingScale;
        return string.Format(description, damage.ToCurrencyString(), landingDamage.ToCurrencyString());
    }

    // 값이 바뀌지 않는 제목, 버튼, 안내 문구를 현재 언어로 채웁니다.
    private void ApplyFixedTexts()
    {
        SetText(transform, "Top/Title_LineDeco_02_s/Group/Text (TMP)", myChar.GetLocalizedText(200));
        SetText(enhanceAllButton.transform, "Text (TMP)", myChar.GetLocalizedText(202));
        SetText(summonButton.transform, "Text_Title", string.Format(myChar.GetLocalizedText(203), MyObject.SkillSummonAmount));
        SetText(removeButton.transform, "Upgrade_Text", myChar.GetLocalizedText(208));
        SetText(summonRatePopup.transform, "Popup/Title/Text (TMP)", myChar.GetLocalizedText(210));
        SetText(summonRatePopup.transform, "Popup/Info_Text", myChar.GetLocalizedText(211));
        SetText(skillListPopup.transform, "Popup/ScrollRect/Viewport/Content/Info_Text", myChar.GetLocalizedText(213));
        SetText(summonResultPopup.transform, "Popup/Title/Text (TMP)", myChar.GetLocalizedText(214));
    }

    private static void SetText(Transform root, string path, string text)
    {
        root.Find(path).GetComponent<TMP_Text>().text = text;
    }

    #endregion

    #region 초기 연결

    private void InitSkillItems()
    {
        skillItems = new SkillItemUI[skillContent.childCount];

        for (int i = 0; i < skillItems.Length; i++)
        {
            var type = (SkillType)i;
            skillItems[i] = new SkillItemUI(skillContent.GetChild(i));
            skillContent.GetChild(i).GetComponent<Button>().onClick.AddListener(() => OpenSkillInfo(type));
        }
    }

    private void InitBottomButtons()
    {
        enhanceAllColor = FindInButton(enhanceAllButton, "Bg").GetComponent<Image>().color;
        summonColor = FindInButton(summonButton, "Bg").GetComponent<Image>().color;
        enhanceAllButton.onClick.AddListener(OnClickEnhanceAll);
        summonButton.onClick.AddListener(OnClickSummon);
    }

    private void InitSkillInfoPopup()
    {
        var popup = skillInfoPopup.transform.Find("Popup");
        infoItem = new SkillItemUI(popup.Find("SkillItem"));
        infoNameText = popup.Find("Text_Name").GetComponent<TMP_Text>();
        infoDescText = popup.Find("Text_Desc").GetComponent<TMP_Text>();
        infoValueText = popup.Find("Text_Value").GetComponent<TMP_Text>();
        infoPassiveText = popup.Find("Passive/Text_TotalBonus").GetComponent<TMP_Text>();

        upgradeButton = popup.Find("Upgrade_Btn").GetComponent<Button>();
        equipButton = popup.Find("Equip_Btn").GetComponent<Button>();
        removeButton = popup.Find("Remove_Btn").GetComponent<Button>();
        upgradeColor = upgradeButton.transform.Find("Bg").GetComponent<Image>().color;
        equipColor = equipButton.transform.Find("Bg").GetComponent<Image>().color;

        upgradeButton.onClick.AddListener(OnClickUpgrade);
        equipButton.onClick.AddListener(OnClickEquip);
        removeButton.onClick.AddListener(OnClickRemove);
        BindClose(skillInfoPopup);
    }

    private void InitSummonRatePopup()
    {
        var popup = summonRatePopup.transform.Find("Popup");
        rateGroup = popup.Find("ListItem_DropRateInfo/Group_Grade");
        rateLevelText = popup.Find("Text_ViewLevel").GetComponent<TMP_Text>();
        prevLevelButton = popup.Find("Prev_Btn").GetComponent<Button>();
        nextLevelButton = popup.Find("Next_Btn").GetComponent<Button>();
        rateProgressView = popup.Find("SummonLevel").GetComponent<SummonLevelView>();

        prevLevelButton.onClick.AddListener(() => ShowSummonRate(viewLevel - 1));
        nextLevelButton.onClick.AddListener(() => ShowSummonRate(viewLevel + 1));
        summonRatePopup.transform.Find("Button_Info").GetComponent<Button>().onClick.AddListener(OpenSkillList);
        summonInfoButton.onClick.AddListener(OpenSummonRate);
        BindClose(summonRatePopup);
    }

    private void BindClose(GameObject popup)
    {
        var button = popup.transform.Find("Popup/Button_Close_01").GetComponent<Button>();
        button.onClick.AddListener(() => popup.SetActive(false));
    }

    #endregion

    #region 스킬 화면

    // 스킬의 수량, 레벨, 장착 상태가 바뀐 뒤에 호출합니다.
    public void Refresh()
    {
        // 보유한 스킬만 목록에 보여 줍니다.
        for (int i = 0; i < skillItems.Length; i++)
        {
            skillContent.GetChild(i).gameObject.SetActive(myChar.SkillLevels[i] > 0);
            SetSkillItem(skillItems[i], (SkillType)i);
        }

        for (int i = 0; i < myChar.SkillSet.Length; i++)
            SetEquipSlot(equipSlotGroup.GetChild(i), myChar.SkillSet[i]);

        totalBonusText.text = string.Format(myChar.GetLocalizedText(201), myChar.GetSkillRetentionAttack().ToCurrencyString());
        SetSummonProgress(summonLevelView);
        RefreshBottomButtons();

        if (skillInfoPopup.activeSelf)
            RefreshSkillInfo();
    }

    private void SetSkillItem(SkillItemUI item, SkillType type)
    {
        int index = (int)type;
        int level = myChar.SkillLevels[index];
        int count = myChar.SkillCounts[index];
        int required = myChar.GetSkillRequiredCount(type);
        bool owned = level > 0;
        bool isMax = owned && required <= 0;

        item.normal.SetActive(owned);
        item.disabled.SetActive(!owned);
        item.icon.sprite = UiManager.Instance.GetSkillIcon(index);
        item.disabledIcon.sprite = item.icon.sprite;
        item.background.color = UiManager.Instance.bgColor[index / SkillsPerGrade];

        item.levelText.text = owned ? $"Lv.{level}" : "";
        item.countText.text = isMax ? "MAX" : owned ? $"{count}/{required}" : "";
        item.slider.value = isMax ? item.slider.maxValue
            : owned ? item.slider.maxValue * Mathf.Clamp01((float)count / required) : 0f;

        bool canUpgrade = myChar.CanUpgradeSkill(type);
        item.upgrade.SetActive(canUpgrade);
        if (item.alert != null)
            item.alert.gameObject.SetActive(canUpgrade);
        item.check.SetActive(IsEquipped(type));
    }

    // 스킬북 수량을 표시하고, 강화나 소환이 가능할 때만 버튼과 빨간 알림 점을 켭니다.
    private void RefreshBottomButtons()
    {
        displayedSkillBook = myChar.SkillBook;     // Update에서 수량 변화를 비교할 기준값
        skillBookText.text = myChar.SkillBook.ToCurrencyString();

        bool canUpgrade = myChar.HasUpgradableSkill();
        bool canSummon = myChar.CanSummonSkill();

        SetButtonState(enhanceAllButton, canUpgrade, enhanceAllColor);
        SetButtonState(summonButton, canSummon, summonColor);
        enhanceAllButton.transform.Find(AlertName).gameObject.SetActive(canUpgrade);
        summonButton.transform.Find(AlertName).gameObject.SetActive(canSummon);
        skillTabAlert.SetActive(canUpgrade || canSummon);
    }

    private void OnClickEnhanceAll()
    {
        myChar.UpgradeAllSkills();
        Refresh();
    }

    private void OnClickSummon()
    {
        var results = myChar.SummonSkills();
        if (results == null)
            return;

        Refresh();
        ShowSummonResult(results);
    }

    private void SetEquipSlot(Transform slot, SkillType type)
    {
        bool equipped = type != SkillType.None;
        slot.Find("Normal").gameObject.SetActive(equipped);
        slot.Find("Empty").gameObject.SetActive(!equipped);

        if (!equipped)
            return;

        int index = (int)type;
        slot.Find("Normal/Bg(Mask)").GetComponent<Image>().color = UiManager.Instance.bgColor[index / SkillsPerGrade];
        slot.Find("Normal/Bg(Mask)/Skill").GetComponent<Image>().sprite = UiManager.Instance.GetSkillIcon(index);
    }

    private void SetSummonProgress(SummonLevelView view)
    {
        var data = myChar.SkillSummonDataMgr.GetTemplate(myChar.SkillSummonLevel);
        view.Set(myChar.SkillSummonLevel, myChar.SkillSummonCnt, data.NextCnt);
    }

    private bool IsEquipped(SkillType type)
    {
        return System.Array.IndexOf(myChar.SkillSet, type) >= 0;
    }

    #endregion

    #region 스킬 정보 팝업

    private void OpenSkillInfo(SkillType type)
    {
        selectedSkill = type;
        RefreshSkillInfo();
        skillInfoPopup.SetActive(true);
    }

    private void RefreshSkillInfo()
    {
        int index = (int)selectedSkill;
        int grade = index / SkillsPerGrade;
        int level = myChar.SkillLevels[index];
        int shownLevel = Mathf.Max(1, level);   // 미보유 스킬은 1레벨 수치를 미리 보여 줍니다.
        bool owned = level > 0;
        var skill = myChar.SkillDataMgr.GetTemplate(index);

        SetSkillItem(infoItem, selectedSkill);
        infoNameText.text = $"[{myChar.GetLocalizedText(grade)}] {myChar.GetLocalizedText(300 + index)}";
        infoNameText.color = UiManager.Instance.bgColor[grade];

        double value = skill.GetSkillValue(shownLevel);
        infoDescText.text = GetSkillDescription(selectedSkill, value);
        infoValueText.text = IsBuffSkill(selectedSkill)
            ? string.Format(myChar.GetLocalizedText(205), value.ToCurrencyString())
            : string.Format(myChar.GetLocalizedText(204), value.ToString("0.#"));
        infoPassiveText.text = string.Format(myChar.GetLocalizedText(206), skill.GetRetentionValue(shownLevel).ToCurrencyString());

        // 수량이 부족하거나 최대 레벨이면 누를 수 없습니다.
        bool isMax = owned && myChar.GetSkillRequiredCount(selectedSkill) <= 0;
        SetButton(upgradeButton, myChar.GetLocalizedText(isMax ? 112 : 109), myChar.CanUpgradeSkill(selectedSkill), upgradeColor);

        bool equipped = IsEquipped(selectedSkill);
        bool hasEmptySlot = IsEquipped(SkillType.None);
        removeButton.gameObject.SetActive(equipped);
        equipButton.gameObject.SetActive(!equipped);
        SetButton(equipButton, myChar.GetLocalizedText(owned && !hasEmptySlot ? 209 : 207), owned && hasEmptySlot, equipColor);
    }

    // 공격력에 곱하는 계수가 아니라 고정 수치를 더하는 스킬입니다.
    private static bool IsBuffSkill(SkillType type)
    {
        return type == SkillType.MagicPotion || type == SkillType.MagicOverdrive || type == SkillType.Eclipse;
    }

    private static void SetButton(Button button, string label, bool canClick, Color activeColor)
    {
        button.transform.Find("Upgrade_Text").GetComponent<TMP_Text>().text = label;
        SetButtonState(button, canClick, activeColor);
    }

    // 누를 수 없는 버튼은 회색으로 바꿉니다.
    private static void SetButtonState(Button button, bool canClick, Color activeColor)
    {
        button.interactable = canClick;
        FindInButton(button, "Bg").GetComponent<Image>().color = canClick ? activeColor : new Color32(109, 109, 109, 255);
        FindInButton(button, "Light").gameObject.SetActive(canClick);
        FindInButton(button, "HighLight").gameObject.SetActive(canClick);
    }

    // 소환 버튼만 배경 이미지가 Button_02_Gray 안에 들어 있습니다.
    private static Transform FindInButton(Button button, string childName)
    {
        var frame = button.transform.Find("Button_02_Gray");
        return (frame != null ? frame : button.transform).Find(childName);
    }

    private void OnClickUpgrade()
    {
        if (myChar.UpgradeSkill(selectedSkill))
            Refresh();
    }

    private void OnClickEquip()
    {
        int emptySlot = System.Array.IndexOf(myChar.SkillSet, SkillType.None);
        if (emptySlot < 0 || myChar.SkillLevels[(int)selectedSkill] <= 0)
            return;

        skillManager.EquipSkill(emptySlot, selectedSkill);
        Refresh();
    }

    private void OnClickRemove()
    {
        int slot = System.Array.IndexOf(myChar.SkillSet, selectedSkill);
        if (slot < 0)
            return;

        skillManager.EquipSkill(slot, SkillType.None);
        Refresh();
    }

    #endregion

    #region 소환 결과 팝업

    // 뽑은 순서대로 아이콘과 이름을 채웁니다. 같은 스킬이 여러 번 나오면 각각 보여 줍니다.
    private void ShowSummonResult(MyObject.SkillSummonResult[] results)
    {
        var popup = summonResultPopup.transform.Find("Popup");

        for (int i = 0; i < results.Length; i++)
        {
            int index = (int)results[i].Type;
            var item = popup.Find($"Result_{i}");
            var background = item.Find("SkillFrameArea/SkillFrame_01/Normal/Bg(Mask)");

            // 배경색으로 등급을 구분합니다.
            background.GetComponent<Image>().color = UiManager.Instance.bgColor[index / SkillsPerGrade];
            background.Find("Skill").GetComponent<Image>().sprite = UiManager.Instance.GetSkillIcon(index);
            item.Find("Text_Name").GetComponent<TMP_Text>().text = myChar.GetLocalizedText(300 + index);
            item.Find("Text_New").gameObject.SetActive(results[i].IsNew);
        }

        summonResultPopup.SetActive(true);
    }

    #endregion

    #region 소환 확률 팝업

    // 현재 소환 레벨의 확률부터 보여 줍니다.
    private void OpenSummonRate()
    {
        SetSummonProgress(rateProgressView);
        ShowSummonRate(myChar.SkillSummonLevel);
        summonRatePopup.SetActive(true);
    }

    private void ShowSummonRate(int level)
    {
        int maxLevel = myChar.SkillSummonDataMgr.GetCount();
        viewLevel = Mathf.Clamp(level, 1, maxLevel);
        prevLevelButton.interactable = viewLevel > 1;
        nextLevelButton.interactable = viewLevel < maxLevel;

        rateLevelText.text = $"{myChar.GetLocalizedText(15)} {viewLevel}";
        if (viewLevel == myChar.SkillSummonLevel)
            rateLevelText.text += $" ({myChar.GetLocalizedText(104)})";

        var rates = myChar.SkillSummonDataMgr.GetTemplate(viewLevel).GradeRates;
        for (int i = 0; i < rates.Length; i++)
        {
            var row = rateGroup.Find(((EquipmentGrade)i).ToString());
            row.Find("Text_Grade").GetComponent<TMP_Text>().text = myChar.GetLocalizedText(i);
            row.Find("Text_Value").GetComponent<TMP_Text>().text = $"{rates[i]:0.00}%";
        }
    }

    // 확률 팝업에서 보고 있던 레벨을 기준으로 스킬별 확률을 보여 줍니다.
    private void OpenSkillList()
    {
        var rates = myChar.SkillSummonDataMgr.GetTemplate(viewLevel).GradeRates;
        SetText(skillListPopup.transform, "Popup/Title/Text (TMP)", string.Format(myChar.GetLocalizedText(212), viewLevel));

        var scroll = skillListPopup.GetComponentInChildren<ScrollRect>(true);
        for (int i = 0; i < rates.Length; i++)
        {
            var section = scroll.content.Find(((EquipmentGrade)i).ToString());
            section.Find("Text_Panel/Tier_Text").GetComponent<TMP_Text>().text = myChar.GetLocalizedText(i);
            section.Find("Text_Panel/Rate_Text").GetComponent<TMP_Text>().text = $"{rates[i]:0.00}%";

            // 같은 등급의 스킬은 모두 같은 확률로 나옵니다.
            var group = section.Find("Group_Grade");
            string skillRate = $"{(double)rates[i] / group.childCount:0.0000}%";
            foreach (Transform item in group)
                item.Find("Text (TMP)").GetComponent<TMP_Text>().text = skillRate;
        }

        skillListPopup.SetActive(true);
        scroll.verticalNormalizedPosition = 1f;
    }

    #endregion
}
