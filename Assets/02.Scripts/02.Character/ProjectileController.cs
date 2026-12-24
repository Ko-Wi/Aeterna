using UnityEngine;
using PathologicalGames;

public class ProjectileController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float lifeTime = 3f;

    [SerializeField] private GameObject hiatEffect;

    [Header("효과음")]
    [SerializeField] private AudioClip shootSound;               // 발사할 때
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.5f;
    [SerializeField] private AudioClip hitSound;                 // 몬스터에 맞았을 때
    [SerializeField, Range(0f, 1f)] private float hitVolume = 0.5f;

    private Rigidbody2D __rigidbody2D;
    private MonsterController target;
    private Vector2 lastDirection = Vector2.right;
    private double damage;
    private float timer;
    private bool hasHit;

    private SpawnPool projectilePool;

    // 투사체 생성 당시 타겟의 소환 번호
    private uint targetSpawnVersion;

    // 발사할 때 결정된 크리티컬 여부를 저장합니다.
    private bool isCritical;

    // 체크한 투사체는 이동 방향에 맞춰 회전합니다.
    [SerializeField] private bool rotateTowardsTarget;

    // 처음 지정했던 생애의 몬스터가 아직 살아 있는지 확인
    private bool HasValidTarget => target != null && target.IsTargetable && target.SpawnVersion == targetSpawnVersion;

    private void Awake()
    {
        __rigidbody2D = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;

        if (timer >= lifeTime)
        {
            //Destroy(gameObject);
            ReleaseProjectile();
            return;
        }

        // 원래 타겟이 살아 있을 때만 방향 갱신
        if (HasValidTarget)
        {
            UpdateDirection();
        }
        else // 타겟을 잃으면 참조를 해제하고 기존 방향으로 계속 이동
        {
            target = null;
        }

        // 타겟이 사망하거나 삭제되면 마지막 방향으로 계속 이동한다.
        Vector2 nextPosition = __rigidbody2D.position
            + lastDirection * moveSpeed * Time.fixedDeltaTime;

        __rigidbody2D.MovePosition(nextPosition);
    }

    // 투사체의 공격 대상과 발사 시점의 데미지를 설정합니다.
    public void Init(MonsterController target, double damage, bool critical = false)
    {
        this.target = target;
        this.damage = damage;
        isCritical = critical;

        // 이전 발사에서 사용한 상태를 초기화합니다.
        timer = 0f;
        hasHit = false;
        lastDirection = Vector2.right;

        // 같은 몬스터 오브젝트가 재소환된 경우를 구분합니다.
        targetSpawnVersion = target != null ? target.SpawnVersion : 0;

        UpdateDirection();

        // 효과음을 비워 둔 투사체(평타 등)는 소리 없이 발사합니다.
        if (shootSound != null)
            SoundManager.Instance.SoundSfx(shootSound, shootVolume);
    }

    // 풀에서 꺼낼 때 PathologicalGames가 자동으로 호출합니다.
    private void OnSpawned(SpawnPool pool)
    {
        projectilePool = pool;
    }
    private void ReleaseProjectile()
    {
        target = null;

        if (projectilePool != null)
            projectilePool.Despawn(transform);
        else
            Destroy(gameObject);
    }

    private void UpdateDirection()
    {
        if (target == null)
            return;

        Vector2 direction = (Vector2)target.transform.position - __rigidbody2D.position;

        // 타겟과 위치가 겹치면 마지막 이동 방향을 유지합니다.
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        lastDirection = direction.normalized;

        if (rotateTowardsTarget)
        {
            // 워터볼의 머리가 향한 오른쪽(+X)을 기준으로 몬스터 쪽을 바라봅니다.
            float angle = Mathf.Atan2(lastDirection.y, lastDirection.x) * Mathf.Rad2Deg;
            __rigidbody2D.rotation = angle;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 타겟이 사망하거나 재소환된 경우 공격하지 않음
        if (hasHit || !HasValidTarget)
            return;

        MonsterController monster = other.GetComponent<MonsterController>();

        if (monster == null || monster != target)
            return;

        hasHit = true;
        Hit(monster);
    }

    private void Hit(MonsterController monster)
    {
        if (hiatEffect != null)
            Instantiate(hiatEffect, transform.position, Quaternion.identity);

        if (hitSound != null)
            SoundManager.Instance.SoundSfx(hitSound, hitVolume);

        // 최종 데미지와 크리티컬 여부를 전달합니다.
        // 몬스터는 이 결과로 피해를 적용하고 크리티컬 UI를 표시합니다.
        monster.AttackHit(damage, isCritical);

        //Destroy(gameObject);
        ReleaseProjectile();
    }
}
