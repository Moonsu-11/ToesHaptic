using UnityEngine;
using UnityEngine.AI;

public class RandomNavMeshMovement : MonoBehaviour
{
    public NavMeshAgent agent;
    public float range = 10f;  // 이동 반경 (NavMesh 범위에 맞게 조절)

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // 자동 회전 끄기, 스크립트에서 직접 부드러운 회전 처리하기 위함
        agent.updateRotation = false;

        SetRandomDestination();
    }

    void Update()
    {
        // 목적지 도착 시 새로운 목적지 설정
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            SetRandomDestination();
        }

        // 현재 이동 방향에 맞춰 부드럽게 회전 처리
        Vector3 direction = agent.velocity.normalized;
        if (direction.sqrMagnitude > 0.01f)  // 충분히 움직일 때만 회전
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
        }
    }

    void SetRandomDestination()
    {
        // 현재 위치 기준 반경 내 무작위 위치 샘플링
        Vector3 randomDirection = Random.insideUnitSphere * range;
        randomDirection += transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, range, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }
}
