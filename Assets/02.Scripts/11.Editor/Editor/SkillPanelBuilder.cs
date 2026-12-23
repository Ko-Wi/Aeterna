using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// GUI Pro-MinimalGame의 스킬 데모 화면(Character_Skill)을 바탕으로
// 우리 게임용 스킬 화면 프리팹 두 개를 만듭니다.
//  - SkillPanel          : 스킬 화면 본체
//  - CharacterPanelTabs  : 하단 '스킬 / 펫 / 연구' 탭 (각 패널을 켜고 끄기 위해 CharacterPanel에 따로 둡니다)
// 메뉴: Aeterna > UI > 스킬 화면 프리팹 만들기
// 두 프리팹 모두 개발자님이 CharacterPanel 아래로 끌어다 놓아 사용합니다.
public static class SkillPanelBuilder
{
    private const string DemoPath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs~DemoScenes/Character_Skill.prefab";
    private const string ItemPath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs~DemoLayout/ListItem_Skill.prefab";
    private const string FontPath = "Assets/08.Fonts/ONE Mobile POP/Font/ONE Mobile POP SDF.asset";
    private const string SavePath = "Assets/04.Prefabs/04.UI/03.Skill/SkillPanel.prefab";
    private const string TabsSavePath = "Assets/04.Prefabs/04.UI/03.Skill/CharacterPanelTabs.prefab";
    private const string InfoButtonPath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs_Button/Button_Info.prefab";
    private const string LevelBarPath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs_Slider/Slider_02_Blue.prefab";

    private const string OutlineMaterialPath = "Assets/08.Fonts/ONE Mobile POP/Font/ONE Mobile POP SDF Material[Black].mat";
    private const string DarkFramePath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs_Frame/BasicFrame_Square_R12_NoBorder_TransperDark.prefab";
    private const string PlumButtonPath = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Light/Prefabs/Prefabs_Button/Button_02_Plum.prefab";

    private const int GridColumns = 4;
    private const float GridSpacingX = 60f;
    private const float GridSpacingY = 20f;

    // 기준 해상도 1080x1920 기준 높이입니다. 스킬 목록이 더 많이 보이도록 위쪽을 줄였습니다.
    private const float TopHeight = 170f;        // 제목
    private const float SlotAreaHeight = 190f;   // 장착 슬롯 3칸 (슬롯을 70% 크기로 줄인 높이)
    private const float EquipSlotScale = 0.7f;   // 장착 슬롯 아이콘 크기 (30% 축소)
    private const float BonusAreaHeight = 90f;   // 총 공격력 증가 표시줄
    private const float ScrollBottomMargin = 20f; // 목록 아래 '모두 강화' 버튼을 뺀 뒤 남기는 여백

    // 하단 버튼 줄: 기존 두 버튼을 왼쪽으로 옮기고, 오른쪽에 정보·소환 횟수 버튼 세로 줄을 둡니다.
    private const float ButtonsShiftX = -55f;
    private const float SideColumnX = 444f;
    private const float SideColumnWidth = 120f;
    private const int SummonPrice = 200;         // 5회 소환 가격 (임시값)

    // 데모의 영어 문구를 게임 문구로 바꿉니다. 목록에 없는 문구는 그대로 둡니다.
    private static readonly Dictionary<string, string> TextMap = new Dictionary<string, string>
    {
        { "Skill", "스킬" },
        { "Trait", "펫" },
        { "Artifact", "연구" },
        { "Enhance All", "모두 강화" },
        { "Summon x1", "모두 강화" },   // 왼쪽 버튼은 '모두 강화'로 씁니다.
        { "Summon x10", "소환 x5" },   // 오른쪽 버튼이 소환 버튼입니다. (5회 소환)
    };

    [MenuItem("Aeterna/UI/스킬 화면 프리팹 만들기")]
    private static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SavePath) != null &&
            !EditorUtility.DisplayDialog("스킬 화면", "SkillPanel / CharacterPanelTabs 프리팹을 새로 만들어 덮어쓸까요?", "덮어쓰기", "취소"))
            return;

        var itemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPath);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
        if (itemPrefab == null || AssetDatabase.LoadAssetAtPath<GameObject>(DemoPath) == null)
        {
            Debug.LogError("[SkillPanelBuilder] GUI Pro-MinimalGame 데모 프리팹을 찾지 못했습니다. 에셋 경로를 확인해 주세요.");
            return;
        }

        ReadSkillVisuals(out var icons, out var gradeColors);

        // 프리팹 전용 미리보기 공간에서 작업하므로 열려 있는 씬은 건드리지 않습니다.
        var root = PrefabUtility.LoadPrefabContents(DemoPath);
        try
        {
            root.name = "SkillPanel";
            Stretch((RectTransform)root.transform);

            // 메인 씬에 이미 있는 상단 재화 바와 하단 메뉴는 뺍니다.
            DestroyChild(root.transform, "ResourceBar_Group");
            DestroyChild(root.transform, "Tab_01_BottomFlushMenu");

            // 글꼴과 문구를 먼저 바꾸고, 아래에서 새로 만드는 것들은 각자 글꼴을 지정합니다.
            ApplyTexts(root, font);
            SetupLayout(root.transform, font);
            SetupEquipSlots(FindDeep(root.transform, "Group_SkillSlot"));
            SetupGrid(FindDeep(root.transform, "Content"), itemPrefab, icons, gradeColors, font, outline);
            SetupTabs(FindDeep(root.transform, "Tab_02_BoxMenu_Text"));
            SetupBottomButtons(root.transform, font, outline);

            // 탭은 SkillPanel에서 빼서 CharacterPanel용 프리팹으로 따로 저장합니다.
            SaveTabsPrefab(root);

            PrefabUtility.SaveAsPrefabAsset(root, SavePath, out bool saved);
            if (!saved)
            {
                Debug.LogError("[SkillPanelBuilder] 프리팹 저장에 실패했습니다: " + SavePath);
                return;
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        PlaceTabsInScene();

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SavePath);
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
        Debug.Log("[SkillPanelBuilder] 스킬 화면 프리팹을 만들었습니다: " + SavePath +
                  (icons == null ? " (UiManager를 찾지 못해 아이콘 없이 만들었습니다. MainScene을 연 상태에서 다시 실행해 주세요.)" : ""));
    }

    // 열려 있는 씬의 CharacterPanel 아래에 탭이 없으면 맨 아래(가장 위에 그려지는 자리)에 넣습니다.
    // 씬은 저장하지 않으니, 확인 후 개발자님이 저장하시면 됩니다.
    private static void PlaceTabsInScene()
    {
        var tabsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TabsSavePath);
        if (tabsPrefab == null)
            return;

        Transform characterPanel = null;
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "CharacterPanel")
            {
                characterPanel = t;
                break;
            }
        }
        if (characterPanel == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] 열린 씬에서 CharacterPanel을 찾지 못해 탭을 넣지 못했습니다.");
            return;
        }

        var existing = characterPanel.Find("CharacterPanelTabs");
        if (existing != null)
        {
            existing.SetAsLastSibling();
            Debug.Log("[SkillPanelBuilder] CharacterPanel 아래에 탭이 이미 있습니다: 맨 아래로 옮겼습니다.");
            return;
        }

        var tabs = (GameObject)PrefabUtility.InstantiatePrefab(tabsPrefab, characterPanel);
        Undo.RegisterCreatedObjectUndo(tabs, "CharacterPanelTabs 배치");
        tabs.transform.SetAsLastSibling();
        EditorSceneManager.MarkSceneDirty(tabs.scene);
        Debug.Log("[SkillPanelBuilder] CharacterPanel 아래에 CharacterPanelTabs를 넣었습니다. 씬을 저장해 주세요.");
    }

    // 전투 HUD가 쓰는 스킬 아이콘과 등급 색상을 MainScene의 UiManager에서 가져옵니다.
    private static void ReadSkillVisuals(out Sprite[] icons, out Color[] gradeColors)
    {
        icons = null;
        gradeColors = null;

        var ui = Object.FindFirstObjectByType<UiManager>();
        if (ui == null)
            return;

        gradeColors = ui.bgColor;
        var so = new SerializedObject(ui);
        var prop = so.FindProperty("SkillIcons");
        if (prop == null || !prop.isArray)
            return;

        icons = new Sprite[prop.arraySize];
        for (int i = 0; i < icons.Length; i++)
            icons[i] = prop.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
    }

    // 상단 장착 슬롯 3칸은 처음에는 빈 칸으로 보여 줍니다.
    private static void SetupEquipSlots(Transform group)
    {
        if (group == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] Group_SkillSlot을 찾지 못했습니다.");
            return;
        }

        // 슬롯 묶음 전체를 줄여서 아이콘과 간격이 같은 비율로 작아지게 합니다.
        group.localScale = new Vector3(EquipSlotScale, EquipSlotScale, 1f);

        for (int i = 0; i < group.childCount; i++)
        {
            var frame = group.GetChild(i);
            frame.name = $"EquipSlot_{i}";
            SetActive(frame, "Normal", false);
            SetActive(frame, "Empty", true);
            SetActive(frame, "Lock", false);
            SetActive(frame, "Disabled", false);
        }
    }

    // 데모의 스킬 6개를 지우고 SkillType 순서대로 18개를 4열로 채웁니다.
    private static void SetupGrid(Transform content, GameObject itemPrefab, Sprite[] icons, Color[] gradeColors,
                                  TMP_FontAsset font, Material outline)
    {
        if (content == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] 스킬 목록 Content를 찾지 못했습니다.");
            return;
        }

        for (int i = content.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(content.GetChild(i).gameObject);

        var grid = content.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = GridColumns;
            grid.spacing = new Vector2(GridSpacingX, GridSpacingY);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        int skillCount = System.Enum.GetValues(typeof(SkillType)).Length - 1; // None 제외
        for (int i = 0; i < skillCount; i++)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab, content);
            item.name = $"Skill_{i:00}_{(SkillType)i}";
            ApplyTexts(item, font);

            SetupLevelText(item.transform, outline);
            SetActive(item.transform, "Check", false);              // 장착 표시
            SetActive(item.transform, "Grade_Star_01", false);      // 왼쪽 참고 화면에는 별이 없습니다.

            var frame = FindDeep(item.transform, "SkillFrameArea");
            if (frame != null && frame.childCount > 0)
            {
                var skillFrame = frame.GetChild(0);
                SetActive(skillFrame, "Normal", true);
                SetActive(skillFrame, "Empty", false);
                SetActive(skillFrame, "Lock", false);
                SetActive(skillFrame, "Disabled", false);

                var icon = FindDeep(skillFrame, "Skill")?.GetComponent<Image>();
                if (icon != null && icons != null && i < icons.Length && icons[i] != null)
                    icon.sprite = icons[i];

                // 전투 HUD와 같은 규칙: 등급마다 세 스킬씩, 배경색은 bgColor[index / 3]
                var bg = FindDeep(skillFrame, "Bg(Mask)")?.GetComponent<Image>();
                if (bg != null && gradeColors != null && i / 3 < gradeColors.Length)
                    bg.color = gradeColors[i / 3];
            }

            var upgrade = FindDeep(item.transform, "Slider_Upgrade_01");
            if (upgrade != null)
            {
                // 막대 안(Slider_02_Yellow)에도 같은 이름의 글자가 있어서, 바로 아래 자식을 지정해서 찾습니다.
                SetText(upgrade.Find("Text (TMP)"), "0/2");
                SetActive(upgrade, "Upgrade", false);
                SetActive(upgrade, "Lock", false);
                var slider = upgrade.GetComponentInChildren<Slider>(true);
                if (slider != null)
                    slider.value = slider.minValue;
            }
        }
    }

    // 제목과 장착 슬롯 영역을 줄여서 스킬 목록이 더 많이 보이게 하고, 그 사이에 총 공격력 표시줄을 넣습니다.
    private static void SetupLayout(Transform root, TMP_FontAsset font)
    {
        if (root.Find("Top") is RectTransform top)
        {
            top.anchoredPosition = new Vector2(top.anchoredPosition.x, -TopHeight / 2f);
            top.sizeDelta = new Vector2(top.sizeDelta.x, TopHeight);
        }

        if (root.Find("Middle1") is RectTransform middle1)
        {
            middle1.anchoredPosition = new Vector2(middle1.anchoredPosition.x, -(TopHeight + SlotAreaHeight / 2f));
            middle1.sizeDelta = new Vector2(middle1.sizeDelta.x, SlotAreaHeight);
        }

        if (FindDeep(root, "Group_SkillSlot") is RectTransform slots)
            slots.anchoredPosition = new Vector2(slots.anchoredPosition.x, -SlotAreaHeight / 2f);

        if (root.Find("Middle2") is RectTransform middle2)
        {
            middle2.offsetMax = new Vector2(middle2.offsetMax.x, -(TopHeight + SlotAreaHeight));
            // 목록 아래 '모두 강화' 버튼은 하단 버튼 줄로 옮겼으므로 빼고, 그만큼 목록을 넓힙니다.
            DestroyChild(middle2, "Button_02_Convex_Green");
            if (middle2.Find("ScrollRect") is RectTransform scroll)
            {
                scroll.offsetMax = new Vector2(scroll.offsetMax.x, -BonusAreaHeight);
                scroll.offsetMin = new Vector2(scroll.offsetMin.x, ScrollBottomMargin);
            }
            CreateBonusBar(middle2, font);
        }
    }

    // 왼쪽 참고 화면의 '총 공격력 증가: 186%' 줄입니다. 지금은 0%로 표시만 합니다.
    private static void CreateBonusBar(Transform parent, TMP_FontAsset font)
    {
        var framePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DarkFramePath);
        GameObject bar;
        if (framePrefab != null)
        {
            bar = (GameObject)PrefabUtility.InstantiatePrefab(framePrefab, parent);
        }
        else
        {
            bar = new GameObject("TotalBonus", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
        }

        bar.name = "TotalBonus";
        var rt = (RectTransform)bar.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -BonusAreaHeight / 2f);
        rt.sizeDelta = new Vector2(780f, 64f);
        rt.localScale = Vector3.one;

        var textGo = new GameObject("Text_TotalBonus", typeof(RectTransform));
        textGo.transform.SetParent(bar.transform, false);
        Stretch((RectTransform)textGo.transform);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
            text.fontSharedMaterial = font.material;
        }
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = "총 공격력 증가: 0%";
    }

    // 레벨 글자를 아이콘 아래쪽 가운데에 크게 놓습니다. (왼쪽 참고 화면의 'Lv.4' 위치)
    private static void SetupLevelText(Transform item, Material outline)
    {
        var level = item.Find("Text_Level");
        var text = level != null ? level.GetComponent<TMP_Text>() : null;
        if (text == null)
            return;

        float bottom = -30f;
        if (item.Find("SkillFrameArea") is RectTransform frameArea)
            bottom = frameArea.anchoredPosition.y - frameArea.sizeDelta.y / 2f + 24f;

        var rt = (RectTransform)level;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, bottom);
        rt.sizeDelta = new Vector2(150f, 48f);

        text.text = "Lv.1";
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        if (outline != null)
            text.fontSharedMaterial = outline;
    }

    // 데모는 가운데 탭이 선택되어 있어서, 선택 모양을 첫 번째 탭으로 옮기고 '스킬 / 펫 / 연구' 순서로 적습니다.
    private static void SetupTabs(Transform group)
    {
        if (group == null || group.childCount == 0)
            return;

        int skillTab = -1;
        for (int i = 0; i < group.childCount; i++)
        {
            var label = group.GetChild(i).GetComponentInChildren<TMP_Text>(true);
            if (label != null && label.text.Trim() == "스킬")
                skillTab = i;
        }

        if (skillTab > 0)
            SwapLook(group.GetChild(0), group.GetChild(skillTab));

        string[] labels = { "스킬", "펫", "연구" };
        for (int i = 0; i < group.childCount && i < labels.Length; i++)
        {
            var label = group.GetChild(i).GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = labels[i];
        }
    }

    // 하단 버튼 줄: [모두 강화] [스킬 소환 + 가격] [정보 / 소환 횟수]
    private static void SetupBottomButtons(Transform root, TMP_FontAsset font, Material outline)
    {
        var summon = FindDeep(root, "Buttons_Summon") as RectTransform;
        if (summon == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] Buttons_Summon을 찾지 못했습니다.");
            return;
        }

        summon.anchoredPosition = new Vector2(ButtonsShiftX, summon.anchoredPosition.y);

        // 오른쪽 버튼 → '스킬 소환': 보라색으로 바꾸고 글자색을 왼쪽 버튼과 맞춥니다.
        // (왼쪽 버튼 이름을 바꾸기 전에 해야 Buttonx1을 찾을 수 있습니다.)
        var summonButton = summon.Find("Buttonx10");
        SetupSummonButtons(summonButton);

        // 왼쪽 버튼 → '모두 강화': 가격 표시를 숨기고 글자를 버튼 가운데로 옮깁니다.
        var enhanceAll = summon.Find("Buttonx1");
        if (enhanceAll != null)
        {
            enhanceAll.name = "Button_EnhanceAll";
            SetActive(enhanceAll, "GroupArea", false);
            if (enhanceAll.Find("Text_Title") is RectTransform title)
            {
                title.anchorMin = Vector2.zero;
                title.anchorMax = Vector2.one;
                title.offsetMin = Vector2.zero;
                title.offsetMax = Vector2.zero;
                var text = title.GetComponent<TMP_Text>();
                if (text != null)
                    text.alignment = TextAlignmentOptions.Center;
            }
        }

        // 소환 버튼: 5회 소환 고정, 가격 표시
        TMP_Text priceText = null;
        if (summonButton != null)
        {
            summonButton.name = "Button_SkillSummon";
            priceText = FindDeep(summonButton, "Text")?.GetComponent<TMP_Text>();
            if (priceText != null)
            {
                // 에셋 원본은 자동 크기 + 줄바꿈이라 폭이 0으로 잡히면 숫자가 안 보일 수 있어 고정합니다.
                priceText.gameObject.SetActive(true);
                priceText.enableAutoSizing = false;
                priceText.fontSize = 40f;
                priceText.textWrappingMode = TextWrappingModes.NoWrap;
                priceText.overflowMode = TextOverflowModes.Overflow;
                priceText.alignment = TextAlignmentOptions.Left;
                priceText.color = Color.white;
                var element = priceText.GetComponent<LayoutElement>();
                if (element == null)
                    element = priceText.gameObject.AddComponent<LayoutElement>();
                element.minWidth = 70f;
                element.preferredWidth = 70f;
                priceText.text = SummonPrice.ToString();
            }
        }

        // 오른쪽 세로 줄: 위 = 뽑기 확률 정보 버튼, 아래 = 소환 레벨과 다음 레벨까지 남은 횟수
        var parent = summon.parent;
        var side = new GameObject("SideButtons", typeof(RectTransform));
        side.transform.SetParent(parent, false);
        var sideRt = (RectTransform)side.transform;
        sideRt.anchorMin = summon.anchorMin;
        sideRt.anchorMax = summon.anchorMax;
        sideRt.pivot = new Vector2(0.5f, 0.5f);
        sideRt.anchoredPosition = new Vector2(SideColumnX, summon.anchoredPosition.y);
        sideRt.sizeDelta = new Vector2(SideColumnWidth, summon.sizeDelta.y);

        var info = InstantiateUI(InfoButtonPath, sideRt, "Button_SummonInfo");
        if (info != null)
            PlaceInColumn(info, top: true, height: 70f);

        // 정보 버튼 아래: 소환 레벨 + 다음 레벨까지 남은 소환 횟수 막대
        var level = new GameObject("SummonLevel", typeof(RectTransform));
        level.transform.SetParent(sideRt, false);
        PlaceInColumn(level, top: false, height: 80f);

        var levelText = CreateText("Text_Level", level.transform, font, outline, 32f, "Lv.1");
        var levelRt = levelText.rectTransform;
        levelRt.anchorMin = new Vector2(0f, 1f);
        levelRt.anchorMax = new Vector2(1f, 1f);
        levelRt.pivot = new Vector2(0.5f, 1f);
        levelRt.anchoredPosition = Vector2.zero;
        levelRt.sizeDelta = new Vector2(0f, 38f);

        TMP_Text progressText = null;
        Slider progressBar = null;
        var bar = InstantiateUI(LevelBarPath, level.transform, "Slider_SummonExp");
        if (bar != null)
        {
            PlaceInColumn(bar, top: false, height: 40f);
            progressBar = bar.GetComponent<Slider>();
            if (progressBar != null)
            {
                progressBar.interactable = false;
                progressBar.minValue = 0f;
                progressBar.maxValue = 1f;
                progressBar.value = 0f;
            }
            progressText = FindDeep(bar.transform, "Text (TMP)")?.GetComponent<TMP_Text>();
            if (progressText != null)
            {
                if (font != null)
                {
                    progressText.font = font;
                    progressText.fontSharedMaterial = outline != null ? outline : font.material;
                }
                progressText.enableAutoSizing = false;
                progressText.fontSize = 26f;
                progressText.text = "0/10";
            }
        }

        var view = level.AddComponent<SummonLevelView>();
        var so = new SerializedObject(view);
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.FindProperty("progressBar").objectReferenceValue = progressBar;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, Material material, float size, string text)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
            tmp.fontSharedMaterial = material != null ? material : font.material;
        }
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    private static GameObject InstantiateUI(string path, Transform parent, string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] 프리팹을 찾지 못했습니다: " + path);
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        return go;
    }

    // 세로 줄 안에서 위쪽 또는 아래쪽에 가로를 꽉 채워 놓습니다.
    private static void PlaceInColumn(GameObject go, bool top, float height)
    {
        var rt = (RectTransform)go.transform;
        float y = top ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, y);
        rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, y);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);
        rt.localScale = Vector3.one;
    }

    // 탭 묶음을 SkillPanel에서 떼어 CharacterPanel용 프리팹으로 저장합니다.
    // 화면 아래에서의 위치는 SkillPanel 안에 있을 때와 같게 맞춥니다.
    private static void SaveTabsPrefab(GameObject panelRoot)
    {
        var tabs = FindDeep(panelRoot.transform, "Tab_02_BoxMenu_Text") as RectTransform;
        if (tabs == null)
        {
            Debug.LogWarning("[SkillPanelBuilder] 탭 묶음을 찾지 못해 CharacterPanelTabs를 만들지 못했습니다.");
            return;
        }

        // 탭 묶음의 중심이 패널 아래에서 얼마나 떨어져 있는지 계산합니다. (Bottom은 아래쪽 기준)
        float centerFromBottom = tabs.anchoredPosition.y;
        if (tabs.parent is RectTransform bottom)
            centerFromBottom += bottom.anchoredPosition.y - bottom.sizeDelta.y * bottom.pivot.y;

        var wrapper = new GameObject("CharacterPanelTabs", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(wrapper, panelRoot.scene);
        try
        {
            var wrt = (RectTransform)wrapper.transform;
            wrt.anchorMin = new Vector2(0f, 0f);
            wrt.anchorMax = new Vector2(1f, 0f);
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.anchoredPosition = new Vector2(0f, centerFromBottom);
            wrt.sizeDelta = new Vector2(0f, tabs.sizeDelta.y);

            tabs.SetParent(wrt, false);
            tabs.anchorMin = tabs.anchorMax = new Vector2(0.5f, 0.5f);
            tabs.anchoredPosition = Vector2.zero;

            PrefabUtility.SaveAsPrefabAsset(wrapper, TabsSavePath, out bool saved);
            if (!saved)
                Debug.LogError("[SkillPanelBuilder] 탭 프리팹 저장에 실패했습니다: " + TabsSavePath);
        }
        finally
        {
            Object.DestroyImmediate(wrapper);
        }
    }

    // 데모의 회색(비활성) 'x10' 버튼을 참고 화면처럼 보라색으로 바꾸고, 글자색은 왼쪽 버튼과 맞춥니다.
    private static void SetupSummonButtons(Transform buttonX10)
    {
        if (buttonX10 == null)
            return;

        var plum = AssetDatabase.LoadAssetAtPath<GameObject>(PlumButtonPath);
        var gray = buttonX10.Find("Button_02_Gray");
        if (plum != null && gray != null)
            CopyLook(plum.transform, gray);

        var buttonX1 = buttonX10.parent != null ? buttonX10.parent.Find("Buttonx1") : null;
        if (buttonX1 == null)
            return;

        var from = buttonX1.GetComponentsInChildren<TMP_Text>(true);
        var to = buttonX10.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < from.Length && i < to.Length; i++)
            to[i].color = from[i].color;
    }

    // 구조가 같은 두 UI의 보이는 상태(켜짐 여부, 이미지, 색)를 서로 바꿉니다.
    private static void SwapLook(Transform a, Transform b)
    {
        var ta = a.GetComponentsInChildren<Transform>(true);
        var tb = b.GetComponentsInChildren<Transform>(true);
        if (ta.Length != tb.Length)
        {
            Debug.LogWarning("[SkillPanelBuilder] 탭 구조가 서로 달라 선택 모양을 옮기지 못했습니다.");
            return;
        }

        for (int i = 0; i < ta.Length; i++)
        {
            if (i > 0)
            {
                bool activeA = ta[i].gameObject.activeSelf;
                ta[i].gameObject.SetActive(tb[i].gameObject.activeSelf);
                tb[i].gameObject.SetActive(activeA);
            }

            var ia = ta[i].GetComponent<Image>();
            var ib = tb[i].GetComponent<Image>();
            if (ia != null && ib != null)
            {
                (ia.sprite, ib.sprite) = (ib.sprite, ia.sprite);
                (ia.color, ib.color) = (ib.color, ia.color);
            }

            var xa = ta[i].GetComponent<TMP_Text>();
            var xb = tb[i].GetComponent<TMP_Text>();
            if (xa != null && xb != null)
                (xa.color, xb.color) = (xb.color, xa.color);
        }
    }

    // source 프리팹의 이미지와 색을 구조가 같은 target에 그대로 옮깁니다.
    private static void CopyLook(Transform source, Transform target)
    {
        var from = source.GetComponentsInChildren<Image>(true);
        var to = target.GetComponentsInChildren<Image>(true);
        if (from.Length != to.Length)
        {
            Debug.LogWarning("[SkillPanelBuilder] 버튼 구조가 달라 보라색으로 바꾸지 못했습니다.");
            return;
        }

        for (int i = 0; i < from.Length; i++)
        {
            to[i].sprite = from[i].sprite;
            to[i].color = from[i].color;
        }
    }

    // 모든 글자를 게임 기본 폰트로 맞추고, 데모 문구는 한국어로 바꿉니다.
    private static void ApplyTexts(GameObject root, TMP_FontAsset font)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (font != null)
            {
                text.font = font;
                text.fontSharedMaterial = font.material;
            }

            string key = text.text.Trim();
            if (TextMap.TryGetValue(key, out var kor))
                text.text = kor;
        }
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void SetText(Transform t, string value)
    {
        var text = t != null ? t.GetComponent<TMP_Text>() : null;
        if (text != null)
            text.text = value;
    }

    // 바로 아래 자식만 찾습니다. (깊이 찾으면 다른 오브젝트의 같은 이름과 섞일 수 있습니다.)
    private static void SetActive(Transform parent, string childName, bool active)
    {
        var child = parent.Find(childName);
        if (child != null)
            child.gameObject.SetActive(active);
    }

    private static void DestroyChild(Transform parent, string childName)
    {
        var child = parent.Find(childName);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
                return t;
        }
        return null;
    }
}
