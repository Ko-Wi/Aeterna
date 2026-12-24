using UnityEngine;

public class EclipseSkill : MonoBehaviour
{
    private double bonusDamage;

    [Header("일식 연출")]
    [SerializeField, Range(0f, 1f)] private float sustainedScale = 0.6f;
    [SerializeField] private Color shadeColor = new Color(.025f, .012f, .1f, 1f);
    [SerializeField, Range(0f, 1f)] private float initialShade = 0.5f;
    [SerializeField, Range(0f, 1f)] private float sustainedShade = 0.28f;

    [Header("효과음")]
    [SerializeField] private AudioClip castSound;                   // 일식이 시작될 때
    [SerializeField, Range(0f, 1f)] private float castVolume = 0.5f;

    private MyObject player;
    private Transform disk, seal;
    private Vector3 diskScale, sealScale;
    private ParticleSystem effects;
    private SpriteRenderer shade;
    private Camera view;
    private float started, expires;
    private static Sprite white;
    public double BonusDamage => bonusDamage;
    public bool IsActive => isActiveAndEnabled && Time.time < expires;

    private void Awake()
    {
        effects = GetComponent<ParticleSystem>();
        disk = transform.Find("Sun/Disk");
        seal = transform.Find("Seal");

        // 프리팹에서 조절한 위치와 크기를 기준으로 등장과 퇴장만 연출합니다.
        diskScale = disk.localScale;
        sealScale = seal.localScale;
        shade = transform.Find("Shade").GetComponent<SpriteRenderer>();
        if (!white)
        {
            var texture = Texture2D.whiteTexture;
            white = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * 0.5f, texture.width);
        }
        shade.sprite = white;
    }

    public void Cast(MyObject character, double damage, float duration)
    {
        player = character;
        bonusDamage = damage;
        view = Camera.main;

        // 재시전은 지속시간만 갱신하고 암전이나 첫 충격파를 반복하지 않습니다.
        if (player.ActiveEclipse != this)
        {
            started = Time.time;
            effects.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effects.Play(true);

            // 이펙트와 마찬가지로 지속 중 재시전에는 반복하지 않습니다.
            if (castSound != null)
                SoundManager.Instance.SoundSfx(castSound, castVolume);
        }
        player.ActiveEclipse = this;
        expires = Time.time + duration;
        Draw();
    }

    private void LateUpdate()
    {
        if (!IsActive)
        {
            gameObject.SetActive(false);
            return;
        }
        Draw();
    }

    private void Draw()
    {
        // 캐릭터를 따라가는 위치는 Player 아래에 설정한 로컬 좌표를 유지합니다.
        float t = Time.time - started;
        float fade = Mathf.Clamp01((expires - Time.time) * 2f);
        float rise = Mathf.SmoothStep(0, 1, t * 2f);
        float settle = Mathf.SmoothStep(0, 1, (t - .5f) * 2f);

        // 금빛 고리, 입자, 마력 흐름은 프리팹의 Particle System에서 조절합니다.
        disk.localScale = diskScale * (rise * Mathf.Lerp(1f, sustainedScale, settle) * fade);
        seal.localScale = sealScale * (rise * fade);

        if (!view)
            return;

        // 배경과 도로 위에만 음영을 표시합니다.
        var pos = view.transform.position;
        shade.transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        shade.transform.localScale = new Vector3(view.aspect, 1f, 1f) * (view.orthographicSize * 2.05f);
        Color color = shadeColor;
        color.a *= Mathf.Lerp(initialShade, sustainedShade, settle) * rise * fade;
        shade.color = color;
    }

    private void OnDisable()
    {
        expires = 0f;
        if (effects)
        {
            effects.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            disk.localScale = diskScale;
            seal.localScale = sealScale;
        }
        if (player && player.ActiveEclipse == this)
            player.ActiveEclipse = null;
    }
}
