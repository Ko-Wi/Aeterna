using System;
using System.Collections.Generic;
using UnityEngine;

public class BackgroundManager : MonoBehaviour
{
    //여기는 기본맵 관련 변수들
    [Header("맵별 필드 오브젝트")]
    [SerializeField] private GameObject[] Field;

    [Header("맵별 Road_Map 이미지")]
    [SerializeField] private Sprite[] Road_Map_Sprite;

    [Header("맵별 장식 오브젝트 묶음")]
    [SerializeField] private GameObject[] Map_Objects;

    [Header("이미지를 변경할 Road_Map")]
    [SerializeField] private SpriteRenderer roadMapRenderer;

    [Header("몇 스테이지마다 맵을 변경할지")]
    [SerializeField, Min(1)] private int stagesPerMap = 5;

    private MyObject myChar;
    private SkillManager skillManager;

    private int lastStage = -1;
    private int currentMapIndex = -1;

    public int CurrentMapIndex => currentMapIndex;

    //던전 및 일반맵전체를 변경하기위한 함수
    [Header("일반 맵 부모 - MainField")]
    [SerializeField] private GameObject mainFieldRoot;

    [Header("던전 맵 부모 - Dungeon_Field")]
    [SerializeField] private GameObject dungeonFieldRoot;

    [Header("이동시킬 플레이어")]
    [SerializeField] private Transform player;

    [Header("던전 목록")]
    [SerializeField] private DungeonMap[] dungeonMaps;

    private bool isInDungeon;
    private int currentDungeonIndex = -1;

    private Vector3 returnPosition;
    private Quaternion returnRotation;
    private Sprite returnRoadSprite;

    public bool IsInDungeon => isInDungeon;
    public int CurrentDungeonIndex => currentDungeonIndex;

    private void Awake()
    {
        // 에디터에서 던전 맵을 켜 둔 채 저장했더라도 항상 일반 맵에서 시작합니다.
        if (mainFieldRoot != null)
            mainFieldRoot.SetActive(true);

        foreach (var map in dungeonMaps)
        {
            map.mapRoot.SetActive(false);
            map.LoadTable();
        }
    }

    private void Start()
    {
        myChar = MyObject.MyChar;
        skillManager = FindFirstObjectByType<SkillManager>();
        RefreshStageMap();
    }

    private void Update()
    {
        RefreshStageMap();
    }

    private void RefreshStageMap()
    {
        if (myChar == null)
            return;

        int stage = Mathf.Max(1, myChar.CurrentStage);

        if (lastStage == stage)
            return;

        if (ApplyStage(stage))
            lastStage = stage;
    }

    public bool ApplyStage(int stage)
    {
        if (Field == null || Field.Length == 0)
            return false;

        int stageIndex = Mathf.Max(1, stage) - 1;

        // 모든 맵을 사용하면 첫 맵부터 반복
        int mapIndex =
            (stageIndex / Mathf.Max(1, stagesPerMap)) % Field.Length;

        // 배경이 같은 스테이지로 이동해도 이전 스킬은 남기지 않습니다.
        // 배경까지 바뀌는 경우에는 ApplyMap에서 한 번만 종료합니다.
        if (mapIndex == currentMapIndex && lastStage >= 0 && lastStage != stage && skillManager)
            skillManager.ResetAllSkills();

        return ApplyMap(mapIndex);
    }

    public bool ApplyMap(int mapIndex)
    {
        if (!ValidateMap(mapIndex))
            return false;

        if (currentMapIndex == mapIndex)
            return true;

        // 최초 배치와 동일한 맵 재요청은 제외하고 전환 직전에 종료합니다.
        if (currentMapIndex >= 0 && skillManager)
            skillManager.ResetAllSkills();

        // 선택한 필드와 장식 묶음만 활성화
        SetActiveMap(Field, mapIndex);
        SetActiveMap(Map_Objects, mapIndex);

        // Road_Map 자체의 이미지만 변경
        roadMapRenderer.sprite = Road_Map_Sprite[mapIndex];

        currentMapIndex = mapIndex;
        return true;
    }

    private bool ValidateMap(int mapIndex)
    {
        if (Field == null || Field.Length == 0 ||
            Road_Map_Sprite == null || Map_Objects == null)
        {
            return false;
        }

        if (Field.Length != Road_Map_Sprite.Length ||
            Field.Length != Map_Objects.Length)
        {
            return false;
        }

        if (mapIndex < 0 || mapIndex >= Field.Length)
            return false;

        if (roadMapRenderer == null ||
            Field[mapIndex] == null ||
            Road_Map_Sprite[mapIndex] == null ||
            Map_Objects[mapIndex] == null)
        {
            return false;
        }

        return true;
    }

    // 던전 선택 화면에서 보상을 보여 줄 때도 사용합니다.
    public DungeonMap GetDungeon(int index)
    {
        return dungeonMaps[index];
    }

    // 일반 맵을 끄고 던전 맵으로 바꾼 뒤, 플레이어를 진입 위치로 옮깁니다.
    // 일반 스테이지의 소환 중지는 DungeonManager에서 먼저 처리합니다.
    public DungeonMap EnterDungeon(int index)
    {
        if (isInDungeon || index < 0 || index >= dungeonMaps.Length)
            return null;

        var map = dungeonMaps[index];

        isInDungeon = true;
        currentDungeonIndex = index;

        mainFieldRoot.SetActive(false);
        dungeonFieldRoot.SetActive(true);
        map.mapRoot.SetActive(true);    // 켜지는 순간 DungeonMapFitter가 화면 비율에 맞춥니다.

        returnPosition = player.position;

        // 캐릭터 그림이 원래 오른쪽을 보므로, 오른쪽의 보스를 향해 뒤집을 필요가 없습니다.
        player.position = map.entryPoint.position;
        return map;
    }

    // 던전 맵을 끄고 플레이어를 원래 자리로 돌려보냅니다.
    public void ExitDungeon()
    {
        if (!isInDungeon)
            return;

        dungeonMaps[currentDungeonIndex].mapRoot.SetActive(false);
        mainFieldRoot.SetActive(true);

        player.position = returnPosition;

        isInDungeon = false;
        currentDungeonIndex = -1;
    }

    private static void SetActiveMap(
        GameObject[] objects,
        int selectedIndex)
    {
        GameObject selectedObject = objects[selectedIndex];

        foreach (GameObject obj in objects)
        {
            if (obj == null)
                continue;

            bool active = obj == selectedObject;

            if (obj.activeSelf != active)
                obj.SetActive(active);
        }
    }
}

[System.Serializable]
public class DungeonMap
{
    public string dungeonName;

    [Header("Dungeon_Field 아래 해당 던전 오브젝트")]
    public GameObject mapRoot;

    [Header("플레이어 진입 위치")]
    public Transform entryPoint;

    [Header("보스 소환 위치")]
    public Transform bossPoint;

    [Header("던전 보스")]
    public GameObject bossPrefab;
    public float bossScale = 0.5f;
    public int openLevel = 100;             // 지금 도전할 수 있는 최대 레벨
    public float bossTimeLimit = 30f;       // 도전 시간(초)

    [Header("레벨별 체력과 보상 표 (Resources/01_Excel의 파일 이름)")]
    public string tableName;

    private readonly DungeonTemplateMgr dataMgr = new DungeonTemplateMgr();

    // 표에 있는 레벨보다 높게는 열리지 않습니다.
    public int MaxLevel => Mathf.Min(openLevel, dataMgr.GetCount());

    // 게임을 시작할 때 BackgroundManager가 한 번 호출합니다.
    public void LoadTable()
    {
        dataMgr.OnDataLoad("01_Excel/" + tableName);
    }

    public double GetBossHp(int floor)
    {
        return dataMgr.GetTemplate(floor).BossHp;
    }

    public int GetReward(int floor)
    {
        return dataMgr.GetTemplate(floor).Reward;
    }

    [Header("던전에서 사용할 Road_Map 이미지")]
    public Sprite roadSprite;
}