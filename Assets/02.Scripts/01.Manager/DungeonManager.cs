using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 던전 입장, 보스전, 퇴장의 순서를 관리합니다.
// 맵 교체는 BackgroundManager, 보스 소환은 SpawnManager가 맡습니다.
public class DungeonManager : MonoBehaviour
{
    private enum State
    {
        None,       // 일반 스테이지
        Entering,   // 화면을 덮는 중 (아직 일반 스테이지)
        Fighting,   // 보스전
        Finished,   // 보스를 잡고 쓰러지는 모습과 보상창을 보여 주는 중
        Leaving     // 화면을 덮는 중 (아직 던전)
    }

    public static DungeonManager Instance { get; private set; }

    [SerializeField] private BackgroundManager backgroundManager;

    [Header("캐릭터와 보스 사이의 최대 거리")]
    [SerializeField] private float maxBossDistance = 2.6f;  // 기본 공격 사거리(3)보다 짧아야 합니다.

    [Header("보스 처치 후 보상창이 뜨기까지의 시간")]
    [SerializeField] private float resultDelay = 2f;

    [Header("던전 선택 화면")]
    [SerializeField] private GameObject dungeonPanel;

    [Header("클리어 보상창")]
    [SerializeField] private GameObject resultPopup;
    [SerializeField] private TMP_Text resultLevelText;
    [SerializeField] private TMP_Text resultRewardText;
    [SerializeField] private Button resultConfirmButton;

    private MyObject myChar;
    private State state = State.None;
    private int dungeonIndex;
    private int floor;      // 이번에 도전하는 층

    public bool IsInDungeon => state == State.Fighting || state == State.Finished || state == State.Leaving;

    private void Awake()
    {
        Instance = this;
        myChar = MyObject.MyChar;
        resultConfirmButton.onClick.AddListener(OnClickResultConfirm);
    }

    // 하단 던전 탭: 스테이지에서는 선택 화면을 열고 닫으며, 보스전 중에는 포기하고 나갑니다.
    public void OnClickDungeonTab()
    {
        if (state == State.None)
            dungeonPanel.SetActive(!dungeonPanel.activeSelf);
        else if (state == State.Fighting)
            Leave();
    }

    // 가장 높은 층에 도전합니다. 열쇠는 여기서 쓰지 않고 클리어했을 때 씁니다.
    public void Challenge(int index)
    {
        // 스테이지 후퇴 화면이 나오는 중에는 입장하지 않습니다.
        if (state != State.None || !CanChallenge(index) || UiManager.Instance.TransitionArea.activeSelf)
            return;

        dungeonIndex = index;
        floor = myChar.DungeonFloors[index];
        state = State.Entering;

        // 화면 전환이 가려지지 않도록 선택 화면을 먼저 닫습니다.
        dungeonPanel.SetActive(false);
        UiManager.Instance.TransitionArea.SetActive(true);
    }

    // 열쇠가 있고, 최대 레벨을 아직 클리어하지 않았을 때만 도전할 수 있습니다.
    public bool CanChallenge(int index)
    {
        return myChar.DungeonKeys[index] > 0 &&
               myChar.DungeonFloors[index] <= backgroundManager.GetDungeon(index).MaxLevel;
    }

    // 소탕은 이미 클리어한 층이 있고 열쇠가 남아 있을 때만 할 수 있습니다.
    public bool CanSweep(int index)
    {
        return myChar.DungeonFloors[index] > 1 && myChar.DungeonKeys[index] > 0;
    }

    // 전투 없이 바로 아래층(마지막으로 클리어한 층)의 보상을 받습니다.
    public void Sweep(int index)
    {
        if (!CanSweep(index))
            return;

        int clearedFloor = myChar.DungeonFloors[index] - 1;
        GiveReward(index, clearedFloor);
        ShowResult(index, clearedFloor);
    }

    // 보상을 주면서 열쇠를 1개 사용합니다.
    private void GiveReward(int index, int clearedFloor)
    {
        myChar.DungeonKeys[index]--;
        myChar.SkillBook += backgroundManager.GetDungeon(index).GetReward(clearedFloor);
    }

    private void Leave()
    {
        state = State.Leaving;
        UiManager.Instance.TransitionArea.SetActive(true);
    }

    // 화면이 완전히 가려졌을 때 ScreenTransitionPanel에서 호출합니다.
    // 던전과 관계없는 전환이면 false를 돌려주어 기존 스테이지 후퇴를 실행하게 합니다.
    public bool OnScreenCovered()
    {
        if (state == State.Entering)
        {
            StartDungeon();
            return true;
        }

        if (state == State.Leaving)
        {
            ReturnToStage();
            return true;
        }

        return false;
    }

    private void StartDungeon()
    {
        SpawnManager.Instance.ClearBattlefield();

        var map = backgroundManager.EnterDungeon(dungeonIndex);
        if (map == null)
        {
            Debug.LogError($"{dungeonIndex}번 던전이 BackgroundManager에 등록되지 않았습니다.", this);
            ReturnToStage();
            return;
        }

        state = State.Fighting;

        // 화면이 넓은 기기에서는 맵이 커져 간격도 벌어지므로, 공격이 닿는 거리로 제한합니다.
        Vector3 playerPosition = map.entryPoint.position;
        Vector3 offset = Vector3.ClampMagnitude(map.bossPoint.position - playerPosition, maxBossDistance);

        if (!SpawnManager.Instance.SpawnDungeonBoss(map.bossPrefab, playerPosition + offset, map.bossScale,
                map.GetBossHp(floor), map.bossTimeLimit))
        {
            Debug.LogError("던전 보스 소환에 실패했습니다.", this);
            ReturnToStage();
        }
    }

    // 던전을 정리하고, 들어오기 전 웨이브를 처음부터 다시 시작합니다.
    private void ReturnToStage()
    {
        SpawnManager.Instance.ClearBattlefield();
        backgroundManager.ExitDungeon();
        state = State.None;
        SpawnManager.Instance.StartSpawning();
    }

    // 성공: 보상을 주고 다음 층을 연 뒤, 보스가 쓰러지면 보상창을 띄웁니다.
    public void OnBossDefeated()
    {
        if (state != State.Fighting)
            return;

        state = State.Finished;

        GiveReward(dungeonIndex, floor);
        myChar.DungeonFloors[dungeonIndex] = floor + 1;

        StartCoroutine(ShowResultAfterDelay());
    }

    private IEnumerator ShowResultAfterDelay()
    {
        yield return new WaitForSeconds(resultDelay);
        ShowResult(dungeonIndex, floor);
    }

    // 클리어와 소탕이 함께 쓰는 보상창입니다. 보상은 이미 지급했으므로 받은 내용만 보여 줍니다.
    private void ShowResult(int index, int clearedFloor)
    {
        resultLevelText.text = $"{myChar.GetLocalizedText(15)} {clearedFloor}";
        resultRewardText.text = backgroundManager.GetDungeon(index).GetReward(clearedFloor).ToCurrencyString();
        resultPopup.SetActive(true);
    }

    // 보상창의 확인 버튼: 보스전을 끝냈으면 스테이지로 돌아가고, 소탕이었다면 창만 닫습니다.
    private void OnClickResultConfirm()
    {
        resultPopup.SetActive(false);

        if (state == State.Finished)
            Leave();
    }

    // 실패: 제한 시간 안에 보스를 잡지 못했습니다.
    public void OnBossTimeout()
    {
        if (state == State.Fighting)
            Leave();
    }
}
