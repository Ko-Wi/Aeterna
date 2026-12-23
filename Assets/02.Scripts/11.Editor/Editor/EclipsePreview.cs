using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 일식 프리팹을 열면 입자가 흐르는 시점에서 정지해 배치를 바로 편집할 수 있습니다.
internal static class EclipsePreview
{
    [InitializeOnLoadMethod]
    private static void Register()
    {
        PrefabStage.prefabStageOpened += ShowPreview;
    }

    private static void ShowPreview(PrefabStage stage)
    {
        if (!stage.prefabContentsRoot.TryGetComponent<EclipseSkill>(out var eclipse))
            return;

        // 프리팹 로딩과 선택 처리가 끝난 뒤 에디터의 미리보기 인스턴스만 갱신합니다.
        EditorApplication.delayCall += () =>
        {
            if (eclipse && PrefabStageUtility.GetCurrentPrefabStage() == stage)
                Preview(eclipse);
        };
    }

    [MenuItem("CONTEXT/EclipseSkill/Preview Eclipse")]
    private static void PreviewFromMenu(MenuCommand command)
    {
        Preview((EclipseSkill)command.context);
    }

    private static void Preview(EclipseSkill eclipse)
    {
        if (Application.IsPlaying(eclipse.gameObject) || EditorUtility.IsPersistent(eclipse))
            return;

        var effects = eclipse.GetComponent<ParticleSystem>();
        if (effects)
        {
            effects.Simulate(1.5f, true, true, false);
            SceneView.RepaintAll();
        }
    }
}
