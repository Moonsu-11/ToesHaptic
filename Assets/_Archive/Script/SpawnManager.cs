//using System.Collections;
//using UnityEngine;

//public class SpawnManager : MonoBehaviour
//{
//    public Transform[] spawnPoints; // 스폰 지점 10개
//    public Transform[] toeTargets;  // 발가락 콜리더 10개
//    public GameObject doctorFishPrefab;

//    void Start()
//    {
//        for (int i = 0; i < spawnPoints.Length; i++)
//        {
//            StartCoroutine(SpawnFishRoutine(spawnPoints[i]));
//        }
//    }

//    private IEnumerator SpawnFishRoutine(Transform spawnPoint)
//    {
//        while (true)
//        {
//            int spawnCount = 2; // 한 번에 2마리씩 생성

//            for (int i = 0; i < spawnCount; i++)
//            {
//                GameObject fish = Instantiate(doctorFishPrefab, spawnPoint.position, Quaternion.identity);
//                DoctorFishController dfc = fish.GetComponent<DoctorFishController>();
//                dfc.Init(spawnPoint, toeTargets); // 초기화 함수로 정보 전달
//            }

//            float waitTime = Random.Range(4f, 6f);
//            yield return new WaitForSeconds(waitTime); // 4~6초 랜덤 대기 후 재생성
//        }
//    }
//}


using System.Collections;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public Transform[] spawnPoints; // 10개 스폰 위치
    public Transform[] toeTargets;  // 10개 발가락 타겟
    public GameObject doctorFishPrefab;

    void Start()
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            StartCoroutine(SpawnFishRoutine(spawnPoints[i]));
        }
    }

    private IEnumerator SpawnFishRoutine(Transform spawnPoint)
    {
        while (true)
        {
            int spawnCount = 2; // 한 번에 2마리 생성

            for (int i = 0; i < spawnCount; i++)
            {
                GameObject fish = Instantiate(doctorFishPrefab, spawnPoint.position, Quaternion.identity);
                DoctorFishController dfc = fish.GetComponent<DoctorFishController>();
                dfc.Init(spawnPoint, toeTargets);
            }

            float waitTime = Random.Range(5f, 7f); // 4~6초 랜덤 대기
            yield return new WaitForSeconds(waitTime);
        }
    }
}
