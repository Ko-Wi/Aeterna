using UnityEngine;

// 던전 맵을 '화면 맨 위 ~ 아래쪽 UI 윗선' 사이에 빈틈없이 맞춥니다.
// UI는 화면 너비, 카메라는 화면 높이를 기준으로 커지기 때문에
// 맵이 보이는 영역의 크기와 비율이 기기마다 다릅니다.
[ExecuteAlways]
public class DungeonMapFitter : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private RectTransform bottomPanel;             // 맵을 가리는 아래쪽 UI (ButtonPanel)
    [SerializeField] private Vector2 mapSize = new Vector2(6.5f, 6.5f);   // 크기 1일 때 맵의 가로, 세로

    private readonly Vector3[] corners = new Vector3[4];

    // 던전에 들어와 맵이 켜지는 순간 맞춰야 캐릭터와 보스의 자리가 정확합니다.
    private void OnEnable()
    {
        if (targetCamera != null && bottomPanel != null)
            Fit();
    }

    // UI 배치가 끝난 뒤에 맞춥니다. 화면 비율이 바뀌어도(폴더블 등) 바로 따라갑니다.
    private void LateUpdate()
    {
        if (targetCamera == null || bottomPanel == null)
            return;

        Fit();
    }

    private void Fit()
    {
        // 아래쪽 UI의 윗선이 게임 화면에서 어느 높이인지 구합니다.
        var canvas = bottomPanel.GetComponentInParent<Canvas>(true).rootCanvas;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        bottomPanel.GetWorldCorners(corners);
        float panelTop = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[1]).y / targetCamera.pixelHeight;

        Vector3 center = targetCamera.transform.position;
        float halfHeight = targetCamera.orthographicSize;
        float top = center.y + halfHeight;
        float bottom = center.y - halfHeight + halfHeight * 2f * Mathf.Clamp(panelTop, 0f, 0.9f);
        float width = halfHeight * 2f * targetCamera.aspect;

        // 가로와 세로 중 더 크게 필요한 쪽에 맞춰 빈 곳이 생기지 않게 합니다.
        float scale = Mathf.Max(width / mapSize.x, (top - bottom) / mapSize.y);

        // 바닥은 항상 보여야 하므로 맵 아래쪽을 UI 윗선에 붙이고, 남는 부분은 위로 넘깁니다.
        transform.localScale = new Vector3(scale, scale, 1f);
        transform.position = new Vector3(center.x, bottom + mapSize.y * scale * 0.5f, transform.position.z);
    }
}
