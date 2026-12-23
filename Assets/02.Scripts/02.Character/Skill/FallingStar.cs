using PathologicalGames;
using UnityEngine;

public class FallingStar : MonoBehaviour
{
    [SerializeField] private float fallSpeed = 18f;
    [SerializeField] private TrailRenderer trail;

    private SpawnPool skillPool;
    private MonsterController target;
    private uint targetSpawnVersion;
    private Vector3 landingPosition;
    private double damage;

    public void Init(SpawnPool pool, MonsterController monster, double attack)
    {
        skillPool = pool;
        target = monster;
        targetSpawnVersion = monster.SpawnVersion;
        landingPosition = monster.transform.position;
        damage = attack;

        // 풀에서 다시 꺼냈을 때 이전 낙하 위치와 새 별이 꼬리로 이어지는 것을 방지합니다.
        trail.Clear();
        trail.emitting = true;
    }

    private void Update()
    {
        // 이동 중인 적을 따라갑니다. 적이 사라지면 마지막으로 확인한 지점에 떨어집니다.
        bool canHit = target != null
            && target.IsTargetable
            && target.SpawnVersion == targetSpawnVersion;

        if (canHit)
            landingPosition = target.transform.position;

        transform.position = Vector3.MoveTowards(
            transform.position, landingPosition, fallSpeed * Time.deltaTime);

        if (transform.position != landingPosition)
            return;

        if (canHit)
            target.AttackHit(damage);

        trail.emitting = false;
        skillPool.Despawn(transform);
    }
}
