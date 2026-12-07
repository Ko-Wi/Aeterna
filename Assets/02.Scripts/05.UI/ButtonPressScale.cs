using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField, Range(0.8f, 1f)]
    private float pressedScale = 0.95f;

    [SerializeField] private AudioClip SoundSFX;

    private Button button;
    private Vector3 originalScale;


    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        button.onClick.AddListener(PlayClickSound);
    }
    private void OnDisable()
    {
        // 버튼이 눌린 채로 창이 닫혀도 크기를 복구합니다.
        transform.localScale = originalScale;
    }

    private void OnDestroy()
    {
        // 스크립트가 제거될 때 등록한 클릭 이벤트를 해제합니다.
        if (button != null)
            button.onClick.RemoveListener(PlayClickSound);
    }

    private void PlayClickSound()
    {
        var soundManager = SoundManager.Instance;

        // 버튼 전용 클립이 있으면 그 소리를 사용합니다.
        var clip = SoundSFX != null ? SoundSFX : soundManager.BtnClickSFX;
        soundManager.SoundSfx(clip);
    }

    // 버튼을 누르는 동안 배경과 자식 UI를 함께 줄입니다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !button.IsInteractable())
            return;

        transform.localScale = originalScale * pressedScale;
    }

    // 손을 떼면 인스펙터에서 설정한 원래 크기로 되돌립니다.
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            transform.localScale = originalScale;
    }

}