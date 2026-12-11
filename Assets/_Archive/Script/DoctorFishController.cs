////using UnityEngine;
////using DG.Tweening;
////using System.Collections;

////public class DoctorFishController : MonoBehaviour
////{
////    private Transform spawnPoint;  // 생성 위치 (복귀지)
////    private Transform[] toeTargets; // 발가락 타겟 배열

////    private bool isActing = false;
////    private int biteCount = 0;

////    // 닥터피쉬 초기화 (스폰 매니저에서 호출)
////    public void Init(Transform spawn, Transform[] toes)
////    {
////        spawnPoint = spawn;
////        toeTargets = toes;

////        StartCoroutine(BehaviorRoutine());
////    }

////    private IEnumerator BehaviorRoutine()
////    {
////        while (true)
////        {
////            // 1. 목표 발가락 랜덤 선택
////            Transform targetToe = toeTargets[Random.Range(0, toeTargets.Length)];

////            // 2. 목표 방향으로 이동 (DOTween 이용, 2초 내외)
////            isActing = true;
////            yield return transform.DOMove(targetToe.position, 2f).SetEase(Ease.InOutSine).WaitForCompletion();

////            // 3. 몸통박치기 6~10회 랜덤 반복
////            biteCount = Random.Range(6, 11); // 6~10회
////            Vector3 dir = (targetToe.position - transform.position).normalized;

////            Sequence seq = DOTween.Sequence();
////            for (int i = 0; i < biteCount; i++)
////            {
////                seq.Append(transform.DOMove(transform.position + dir * 0.02f, 0.25f).SetEase(Ease.InOutSine));
////                seq.Append(transform.DOMove(transform.position, 0.25f).SetEase(Ease.InOutSine));
////            }
////            yield return seq.WaitForCompletion();

////            // 4. 스폰 위치로 복귀 (2초 내외)
////            yield return transform.DOMove(spawnPoint.position, 2f).SetEase(Ease.InOutSine).WaitForCompletion();

////            // 5. 복귀 후 오브젝트 파괴 및 코루틴 종료
////            Destroy(gameObject);
////            yield break;
////        }
////    }
////}


//using UnityEngine;
//using DG.Tweening;
//using System.Collections;

//public class DoctorFishController : MonoBehaviour
//{
//    private Transform spawnPoint;    // 생성된 위치 (복귀지)
//    private Transform[] toeTargets;  // 발가락 타겟 배열

//    private int biteCount = 0;

//    public void Init(Transform spawn, Transform[] toes)
//    {
//        spawnPoint = spawn;
//        toeTargets = toes;
//        StartCoroutine(BehaviorRoutine());
//    }

//    private IEnumerator BehaviorRoutine()
//    {
//        // 1. 랜덤 발가락 타겟 선택
//        Transform targetToe = toeTargets[Random.Range(0, toeTargets.Length)];

//        // 2. 발가락 위치로 부드럽게 이동 (1~1.5초 사이)
//        yield return transform.DOMove(targetToe.position, Random.Range(1.5f, 2.5f))
//            .SetEase(Ease.InOutSine)
//            .WaitForCompletion();

//        // 3. 몸통박치기 6~10회 랜덤 반복 (앞뒤 왕복)
//        biteCount = Random.Range(6, 11);

//        for (int i = 0; i < biteCount; i++)
//        {
//            if (targetToe == null) break; // 타겟 삭제 등 예외 대처

//            Vector3 dir = (targetToe.position - transform.position).normalized;
//            Vector3 forwardPos = transform.position + dir * 0.015f; // 박치기 거리 조절
//            Vector3 originPos = transform.position;

//            // 앞으로 살짝 이동
//            yield return transform.DOMove(forwardPos, 0.35f).SetEase(Ease.InOutSine).WaitForCompletion();

//            // 다시 원래 자리 복귀
//            yield return transform.DOMove(originPos, 0.35f).SetEase(Ease.InOutSine).WaitForCompletion();
//        }

//        // 4. (변경된) 발가락 위치로 부드럽게 재이동 (1.2초)
//        if (targetToe != null)
//        {
//            yield return transform.DOMove(targetToe.position, 1.2f).SetEase(Ease.InOutSine).WaitForCompletion();
//        }

//        // 5. 스폰 위치로 복귀 (2초)
//        yield return transform.DOMove(spawnPoint.position, 2f).SetEase(Ease.InOutSine).WaitForCompletion();

//        // 6. 자기 자신 파괴
//        Destroy(gameObject);
//    }
//}

using UnityEngine;
using DG.Tweening;
using System.Collections;

public class DoctorFishController : MonoBehaviour
{
    private Transform spawnPoint;    // 생성된 위치 (복귀지)
    private Transform[] toeTargets;  // 발가락 타겟 배열

    private int biteCount = 0;

    public void Init(Transform spawn, Transform[] toes)
    {
        spawnPoint = spawn;
        toeTargets = toes;
        StartCoroutine(BehaviorRoutine());
    }

    private IEnumerator MoveToTarget(Vector3 targetPos, float moveDuration)
    {
        Vector3 direction = (targetPos - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            // 부드러운 회전 (0.3초)
            yield return transform.DORotateQuaternion(targetRotation, 0.3f).SetEase(Ease.InOutSine).WaitForCompletion();
        }

        // 회전 끝나면 이동
        yield return transform.DOMove(targetPos, moveDuration).SetEase(Ease.InOutSine).WaitForCompletion();
    }

    private IEnumerator BehaviorRoutine()
    {
        Transform targetToe = toeTargets[Random.Range(0, toeTargets.Length)];

        // 1. 회전 후 발가락 위치로 이동 (1~1.5초 사이)
        yield return MoveToTarget(targetToe.position, Random.Range(4f, 5.5f));

        // 2. 몸통박치기 6~10회 반복 (앞뒤 왕복)
        biteCount = Random.Range(3, 7);

        for (int i = 0; i < biteCount; i++)
        {
            if (targetToe == null) break; // 타겟 삭제 등 예외 대처

            Vector3 dir = (targetToe.position - transform.position).normalized;
            Vector3 forwardPos = transform.position + dir * 0.015f; // 몸통박치기 거리 조절
            Vector3 originPos = transform.position;

            // 몸통박치기 방향 회전 후 앞으로 이동
            yield return MoveToTarget(forwardPos, 0.35f);

            // 다시 원래 자리 복귀 (회전 없이 원위치 이동)
            yield return transform.DOMove(originPos, 0.35f).SetEase(Ease.InOutSine).WaitForCompletion();
        }

        // 3. 변동된 발가락 위치로 부드럽게 재이동 (1.2초)
        if (targetToe != null)
        {
            yield return MoveToTarget(targetToe.position, 1.2f);
        }

        // 4. 스폰 위치로 복귀 (2초)
        yield return MoveToTarget(spawnPoint.position, 5f);

        // 5. 자기 자신 파괴
        Destroy(gameObject);
    }
}
