using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using PathologicalGames;

public interface IEnemy
{
    void AttackHit(double damage, bool Cri = false);
    void EnemyDestroy();
}
public enum EnemyCategory
{
    None,
    Nomal,
    Boss
}
public class MonsterController : MonoBehaviour, IEnemy
{
    MyObject myChar;
    GameManager gameManager;

    public Collider2D _collider2D;

    // 이 몬스터를 소환한 풀
    private SpawnPool monsterPool;

    // 생존 몬스터 수에 포함되어 있는지 확인
    private bool isCounted;

    // 같은 오브젝트가 재소환되었는지 구별하는 번호
    public uint SpawnVersion { get; private set; }

    public EnemyCategory _enemyCategory;
    [SerializeField] private float moveSpeed = 2f;
    public Animator _anim;
    public Transform hpBarPose;

    public double maxHp;
    public double currentHp;

    public GameObject hpBar;
    [SerializeField] private Slider hpBarSlider;
    private RectTransform hpBarRect;
    private Camera mainCamera;


    private PathRoute pathRoute;
    private int currentPointIndex;
    private bool isInitialized;
    private bool isDead;

    // 활성화되어 있고 초기화가 완료된 살아 있는 몬스터만 타겟 가능
    public bool IsTargetable => gameObject.activeInHierarchy && isInitialized && !isDead && currentHp > 0;

    [Header("이동 기준점")]
    [SerializeField] private Transform pathAnchor;

    // 이 몬스터에게 감속을 건 장판과 각 장판의 이동속도 배율입니다.
    private readonly Dictionary<AreaDamageSkill, float> fieldSlows = new Dictionary<AreaDamageSkill, float>();
    private float slowMultiplier = 1f; // 장판 밖에서는 원래 이동속도인 1배
    private Transform slowEffect;
    
    [Header("슬로우 색상")]
    [SerializeField] private Color slowTint = new Color(0.72f, 0.90f, 1f);

    private SpriteRenderer[] monsterSprites; // 몸, 날개, 공격·피격 모션에 사용하는 스프라이트
    private Color[] originalSpriteColors;    // 첫 장판에 들어가기 직전의 색상
    private BossHitReaction hitReaction;     // 던전 보스에만 있는 피격 연출 (없으면 null)

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _collider2D = GetComponent<Collider2D>();
        hitReaction = GetComponent<BossHitReaction>();

        if (_anim != null)
        {
            // 풀 반환으로 비활성화될 때 애니메이션이 변경한 값을 복원
            _anim.writeDefaultValuesOnDisable = true;
        }

        hpBarPose = transform.Find("hpBarPos");
        mainCamera = Camera.main;

        monsterSprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalSpriteColors = new Color[monsterSprites.Length];
    }
    private void Update()
    {
        if (!isInitialized || isDead || pathRoute == null)
            return;

        MoveAlongPath();
    }
    private void LateUpdate()
    {
        if (!isInitialized || isDead)
            return;

        UpdateHpBarPosition();
    }

    public void Init(PathRoute route, int spawnPoint, SpawnPool pool)
    {
        myChar = MyObject.MyChar;
        gameManager = GameManager.Instance;

        if (route == null || route.PointCount == 0 || pool == null) return;

        pathRoute = route;
        currentPointIndex = Mathf.Clamp(spawnPoint, 0, route.PointCount - 1);
        StartLife(pool, true);
    }

    // 던전 보스처럼 길을 따라 돌지 않고 소환된 자리에 서 있는 몬스터를 초기화합니다.
    public void InitStationary(SpawnPool pool)
    {
        myChar = MyObject.MyChar;
        gameManager = GameManager.Instance;

        pathRoute = null;   // 경로가 없으면 Update에서 이동하지 않습니다.
        StartLife(pool, false);
    }

    // 체력, 충돌, 애니메이션을 새로 소환된 상태로 되돌립니다.
    private void StartLife(SpawnPool pool, bool move)
    {
        monsterPool = pool;

        // 초기화 도중에는 타겟으로 선택되지 않도록 처리
        isInitialized = false;

        // 이전 생애를 추적하던 투사체와 구별
        SpawnVersion++;
        currentHp = maxHp;
        isDead = false;

        if (_collider2D != null)
            _collider2D.enabled = true;

        // 정상 외형의 활성 상태를 먼저 복원
        // Body는 켜고, 원래 꺼져 있던 Dead·Hit 이미지는 끔
        //RestoreVisualStates();

        if (_anim != null)
        {
            _anim.SetBool("Death", false);
            _anim.SetBool("Move", move);
        }

        if (hitReaction != null)
            hitReaction.ResetReaction();

        // 이전 생애의 물리 이동값 초기화 — Unity 6 기준
        if (TryGetComponent(out Rigidbody2D body))
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        // 새 HP바를 풀에서 가져와 현재 체력 반영
        // 일반 몬스터만 개별 HP바 생성
        if (_enemyCategory != EnemyCategory.Boss)
        {
            CreateHpBar();
            UpdateHpBar();
        }

        isInitialized = true;

        // 생존 수에 한 번만 포함
        if (!isCounted)
        {
            isCounted = true;
            myChar.AddMonsterCount();
        }
    }

    private void CreateHpBar()
    {
        if (hpBar != null)
            return;

        hpBar = gameManager.GetHPBar();

        hpBarRect = hpBar.GetComponent<RectTransform>();
        hpBarSlider = hpBar.GetComponent<Slider>();

        UpdateHpBarPosition();
    }

    private void UpdateHpBarPosition()
    {
        if (hpBarRect == null || hpBarPose == null || mainCamera == null)
            return;

        Vector3 screenPosition = mainCamera.WorldToScreenPoint(hpBarPose.position);

        hpBarRect.position = screenPosition;
    }


    //몬스터 레인따라 움직이는 Path
    private void MoveAlongPath()
    {
        if (pathRoute == null || pathRoute.PointCount == 0)
            return;

        // 이번 프레임에서 이동할 수 있는 총 거리
        //float remainingDistance = Mathf.Max(0f, moveSpeed) * Time.deltaTime;

        // 이동할 때마다 위치를 확인하므로 장판에서 나오면 다음 이동부터 원래 속도가 됩니다.
        float remainingDistance = Mathf.Max(0f, moveSpeed) * slowMultiplier * Time.deltaTime;

        // 겹친 포인트가 있어도 무한 반복하지 않도록 제한
        int maxSteps = pathRoute.PointCount + 1;

        for (int i = 0; i < maxSteps && remainingDistance > 0f; i++)
        {
            Transform target = pathRoute.GetPoint(currentPointIndex);

            if (target == null)
                return;

            Vector3 currentPosition =
                pathAnchor != null ? pathAnchor.position : transform.position;

            Vector3 direction = target.position - currentPosition;
            float distance = direction.magnitude;

            // 이미 도착했거나 포인트가 겹쳐 있으면 다음 포인트 선택
            if (distance <= 0.0001f)
            {
                currentPointIndex =
                    (currentPointIndex + 1) % pathRoute.PointCount;

                continue;
            }

            Vector3 moveDirection = direction / distance;

            // 진행 방향에 맞춰 좌우 전환
            UpdateFacing(moveDirection);

            // 포인트까지 남은 거리보다 많이 이동하지 않음
            float moveDistance = Mathf.Min(remainingDistance, distance);

            transform.position += moveDirection * moveDistance;
            remainingDistance -= moveDistance;

            if (moveDistance >= distance)
            {
                // 포인트 도착: 남은 이동량으로 다음 구간까지 진행
                currentPointIndex =
                    (currentPointIndex + 1) % pathRoute.PointCount;
            }
            else
            {
                // 이번 프레임의 이동량을 모두 사용
                break;
            }
        }
    }
    private void UpdateFacing(Vector3 moveDirection)
    {
        float horizontalDirection;

        if (Mathf.Abs(moveDirection.x) >= 0.001f)
        {
            // 가로 이동은 실제 이동 방향을 바라봄
            horizontalDirection = moveDirection.x;
        }
        else if (Mathf.Abs(moveDirection.y) >= 0.001f)
        {
            // 아래로 이동(y 음수) → 오른쪽(양수)
            // 위로 이동(y 양수) → 왼쪽(음수)
            horizontalDirection = -moveDirection.y;
        }
        else
        {
            // 이동 방향이 없으면 기존 방향 유지
            return;
        }

        Vector3 scale = transform.localScale;

        // 기본 이미지가 왼쪽을 보므로:
        // 오른쪽 이동은 X 음수, 왼쪽 이동은 X 양수
        float newScaleX = Mathf.Abs(scale.x) *
            (horizontalDirection > 0f ? -1f : 1f);

        if (Mathf.Approximately(scale.x, newScaleX))
            return;

        // 뒤집기 전 이동 기준점의 월드 위치 저장
        Vector3 anchorPosition =
            pathAnchor != null ? pathAnchor.position : transform.position;

        // 일반 몬스터·보스 크기는 유지하고 방향만 변경
        scale.x = newScaleX;
        transform.localScale = scale;

        // PathAnchor가 루트 중앙에서 벗어나 있어도
        // 좌우 전환 때문에 경로상의 위치가 튀지 않도록 유지
        if (pathAnchor != null)
            transform.position += anchorPosition - pathAnchor.position;
    }
    public void AttackHit(double damage, bool Cri = false)
    {
        // 사망했거나 풀에 반환된 몬스터는 데미지를 받지 않음
        if (!IsTargetable)
            return;

        // 발사 후 폭주가 시작되거나 끝난 경우에도 적중 시점의 피해를 표시합니다.
        damage = myChar.GetFinalDamage(damage);

        // 무릎 꿇은 보스는 더 큰 피해를 받습니다.
        if (hitReaction != null)
            damage *= hitReaction.DamageMultiplier;

        currentHp -= damage;

        Vector3 damagePosition = hpBarPose != null ? hpBarPose.position : transform.position + Vector3.up;

        gameManager.ShowDamage(damage, damagePosition, Cri);

        // 체력이 모두 소진되면 사망 처리 시작
        if (currentHp <= 0)
        {
            EnemyDestroy();
        }
        else if (hitReaction != null)
        {
            hitReaction.OnHit((float)(currentHp / maxHp));
        }

        UpdateHpBar();
    }


    public void EnemyDestroy()
    {
        if (isDead)
            return;

        isDead = true;
        isInitialized = false;

        myChar.Gold += 4;

        // 사망 즉시 생존 몬스터 수 감소
        RemoveMonsterCount();

        // 공격 충돌 차단
        if (_collider2D != null)
            _collider2D.enabled = false;

        // HP바를 풀에 반환
        ReturnHpBar();

        if (hitReaction != null)
            hitReaction.OnDeath();

        if (_anim != null && _anim.isActiveAndEnabled && _anim.runtimeAnimatorController != null)
        {
            // 몬스터는 활성 상태로 두고 Death 애니메이션을 보여줌
            _anim.SetBool("Move", false);
            _anim.SetBool("Death", true);
        }
        else
        {
            // 재생할 Animator가 없으면 즉시 회수
            OnDeathAnimationEnd();
        }

        // 실제로 처치한 보스만 기록합니다.
        // OnDespawned()에는 넣지 않아야 실패 시 강제 회수와 구분됩니다.
        if (_enemyCategory == EnemyCategory.Boss)
        {
            SpawnManager.Instance.OnBossDefeated();
        }
    }

    // Death 애니메이션 마지막 이벤트에서 호출
    public void OnDeathAnimationEnd()
    {
        if (!isDead)
            return;

        // 이미 반환된 개체는 중복 반환하지 않음
        if (monsterPool != null && monsterPool.IsSpawned(transform))
        {
            monsterPool.Despawn(transform);
        }
    }

    // 생존 수 중복 감소 방지
    private void RemoveMonsterCount()
    {
        if (!isCounted)
            return;

        isCounted = false;
        myChar.RemoveMonsterCount();
    }

    // HP바 반환 후 참조를 비워 다음 소환 때 다시 가져오도록 처리
    private void ReturnHpBar()
    {
        if (hpBar != null)
            gameManager.ReturnHPBar(hpBar);

        hpBar = null;
        hpBarSlider = null;
        hpBarRect = null;

        // 재소환 전에 모든 장판과의 연결을 끊고 이동속도를 1배로 복원합니다.
        ClearFieldSlows();
    }

    // 장판에 들어갈 때 호출합니다.
    public void AddFieldSlow(AreaDamageSkill field, float slowPercent, Transform effectPrefab)
    {
        // 첫 장판에 들어갈 때만 착색합니다. 두 번째 장판에서는 원래 색을 덮어쓰지 않습니다.
        if (fieldSlows.Count == 0)
            SetSlowTint(true);

        fieldSlows[field] = 1f - slowPercent / 100f;
        RefreshSlowMultiplier();

        // 장판 두 개가 겹쳐도 발밑 이펙트는 하나만 표시합니다.
        if (slowEffect != null || effectPrefab == null)
            return;

        var foot = pathAnchor != null ? pathAnchor : transform;
        var pool = PoolManager.Pools["Skill"];

        // 발밑에 생성하고 자식으로 붙여 몬스터가 이동할 때 함께 따라가게 합니다.
        slowEffect = pool.Spawn(effectPrefab, foot.position, Quaternion.identity, foot);
    }
    // 장판에서 나가거나 해당 장판이 사라질 때 호출합니다.
    public void RemoveFieldSlow(AreaDamageSkill field)
    {
        if (!fieldSlows.Remove(field))
            return;

        RefreshSlowMultiplier();

        // 마지막 장판에서 벗어나면 몸 색을 복원하고 눈송이를 반환합니다.
        if (fieldSlows.Count == 0)
        {
            SetSlowTint(false);
            ReturnSlowEffect();
        }
    }

    private void ReturnSlowEffect()
    {
        if (slowEffect == null)
            return;

        var pool = PoolManager.Pools["Skill"];

        // 몬스터의 자식에서 풀의 자식으로 옮겨 반환합니다.
        pool.Despawn(slowEffect, pool.group);
        slowEffect = null;
    }

    private void RefreshSlowMultiplier()
    {
        slowMultiplier = 1f;

        // 겹친 장판 중 가장 강한 감속 하나를 적용합니다.
        // 남은 장판이 없으면 위에서 설정한 1배가 그대로 유지됩니다.
        foreach (float multiplier in fieldSlows.Values)
            slowMultiplier = Mathf.Min(slowMultiplier, multiplier);
    }

    private void ClearFieldSlows()
    {
        // 장판 안에서 죽거나 풀로 회수될 때, 감속 중이던 몬스터만 색을 복원합니다.
        if (fieldSlows.Count > 0)
            SetSlowTint(false);

        // 몬스터가 먼저 회수되면 장판 쪽에서도 이 몬스터를 제거합니다.
        // 그래야 같은 몬스터 오브젝트가 재소환되었을 때 이전 장판과 연결되지 않습니다.
        foreach (var field in fieldSlows.Keys)
        {
            if (field != null)
                field.ForgetMonster(this);
        }

        fieldSlows.Clear();
        slowMultiplier = 1f;
        ReturnSlowEffect(); // 몬스터가 장판 안에서 죽거나 강제 회수될 때도 눈송이를 반환합니다.
    }

    // 사망으로 회수하거나 강제로 회수할 때 모두 실행되는 정리
    // PathologicalGames가 Despawn 시 자동 호출
    private void OnDespawned(SpawnPool pool)
    {
        isInitialized = false;
        isDead = true;

        // 이미 사망 처리에서 정리했다면 내부 검사에 의해 중복 처리되지 않음
        // 스테이지 정리 등으로 살아 있는 몬스터를 강제 회수할 때도 정리
        RemoveMonsterCount();
        ReturnHpBar();
        // 재소환 전에 모든 장판과의 연결을 끊고 이동속도를 1배로 복원합니다.
        ClearFieldSlows(); 

        if (_collider2D != null)
            _collider2D.enabled = false;

        pathRoute = null;
    }
    private void UpdateHpBar()
    {
        if (hpBarSlider == null)
            return;

        if (maxHp <= 0)
        {
            hpBarSlider.value = 0f;
            return;
        }

        hpBarSlider.value = (float)(currentHp / maxHp);
    }

    private void SetSlowTint(bool apply)
    {
        for (int i = 0; i < monsterSprites.Length; i++)
        {
            var sprite = monsterSprites[i];

            // 그림자와 사망 연출은 기존 색상을 유지합니다.
            if (sprite.name == "Shadow" || sprite.name == "Dead")
                continue;

            Color current = sprite.color;

            if (apply)
            {
                // 착색하기 직전의 색을 저장하므로 원래 색이 다른 부위도 복원할 수 있습니다.
                originalSpriteColors[i] = current;

                sprite.color = new Color(
                    current.r * slowTint.r,
                    current.g * slowTint.g,
                    current.b * slowTint.b,
                    current.a);
            }
            else
            {
                // RGB만 복원하고 애니메이션이 사용 중인 현재 투명도는 유지합니다.
                Color original = originalSpriteColors[i];
                original.a = current.a;
                sprite.color = original;
            }
        }
    }
}
