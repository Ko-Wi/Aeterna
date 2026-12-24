using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 던전 선택 화면과 도전 창을 관리합니다.
public class DungeonPanelUI : MonoBehaviour
{
    // 선택 화면의 던전 카드 한 장입니다. 순서는 BackgroundManager의 Dungeon Maps와 같습니다.
    [Serializable]
    public class DungeonCard
    {
        public Image banner;
        public TMP_Text nameText;
        public TMP_Text levelText;
        public TMP_Text keyText;
        public Button enterButton;
        [TextArea] public string description;   // 도전 창에 보여 줄 설명
    }

    [SerializeField] private BackgroundManager backgroundManager;
    [SerializeField] private DungeonCard[] cards;

    [Header("도전 창")]
    [SerializeField] private GameObject infoPopup;
    [SerializeField] private Image infoBanner;
    [SerializeField] private TMP_Text infoNameText;
    [SerializeField] private TMP_Text infoDescText;
    [SerializeField] private TMP_Text infoLevelText;
    [SerializeField] private TMP_Text infoRewardText;
    [SerializeField] private TMP_Text infoKeyText;
    [SerializeField] private Button sweepButton;
    [SerializeField] private Button challengeButton;
    [SerializeField] private Button closeButton;

    [Header("하단 메뉴")]
    [SerializeField] private GameObject tabFocus;           // 던전 탭의 X 버튼
    [SerializeField] private GameObject[] otherPanels;      // 던전 화면을 열 때 닫을 화면과 탭 표시

    private MyObject myChar;
    private int selectedIndex;

    private void Awake()
    {
        myChar = MyObject.MyChar;

        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].enterButton.onClick.AddListener(() => OpenInfo(index));
        }

        sweepButton.onClick.AddListener(OnClickSweep);
        challengeButton.onClick.AddListener(() => DungeonManager.Instance.Challenge(selectedIndex));
        closeButton.onClick.AddListener(() => infoPopup.SetActive(false));
    }

    private void OnEnable()
    {
        foreach (var panel in otherPanels)
            panel.SetActive(false);

        tabFocus.SetActive(true);
        RefreshCards();
    }

    private void OnDisable()
    {
        // 게임을 끄는 중에는 다른 오브젝트가 먼저 사라졌을 수 있습니다.
        if (tabFocus != null)
            tabFocus.SetActive(false);

        if (infoPopup != null)
            infoPopup.SetActive(false);
    }

    private void RefreshCards()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].levelText.text = GetLevelText(i);
            cards[i].keyText.text = GetKeyText(i);
        }
    }

    private void OpenInfo(int index)
    {
        selectedIndex = index;

        // 그림과 이름은 누른 카드의 것을 그대로 사용합니다.
        var card = cards[index];
        infoBanner.sprite = card.banner.sprite;
        infoNameText.text = card.nameText.text;
        infoDescText.text = card.description;

        RefreshInfo();
        infoPopup.SetActive(true);
    }

    private void RefreshInfo()
    {
        infoLevelText.text = GetLevelText(selectedIndex);
        infoRewardText.text = backgroundManager.GetDungeon(selectedIndex).GetReward(GetShownLevel(selectedIndex)).ToCurrencyString();
        infoKeyText.text = GetKeyText(selectedIndex);

        SetButton(sweepButton, DungeonManager.Instance.CanSweep(selectedIndex));
        SetButton(challengeButton, DungeonManager.Instance.CanChallenge(selectedIndex));
    }

    private void OnClickSweep()
    {
        DungeonManager.Instance.Sweep(selectedIndex);
        RefreshInfo();
        RefreshCards();
    }

    // 누를 수 없는 버튼은 흐리게 보여 줍니다.
    private static void SetButton(Button button, bool usable)
    {
        button.interactable = usable;
        button.GetComponent<CanvasGroup>().alpha = usable ? 1f : 0.45f;
    }

    // 최대 레벨까지 모두 클리어한 뒤에는 최대 레벨을 계속 보여 줍니다.
    private int GetShownLevel(int index)
    {
        return Mathf.Min(myChar.DungeonFloors[index], backgroundManager.GetDungeon(index).MaxLevel);
    }

    private string GetLevelText(int index)
    {
        return $"{myChar.GetLocalizedText(15)} {GetShownLevel(index)}";
    }

    private string GetKeyText(int index)
    {
        return $"{myChar.DungeonKeys[index]}/{MyObject.DungeonMaxKey}";
    }
}
