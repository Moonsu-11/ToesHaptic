using UnityEngine;

public class WaveLineSpawner : MonoBehaviour
{
    [Header("X축 배치")]
    public float spacingX = 0.005f;
    public int countLeft = 50;
    public int countRight = 50;

    private bool hasSpawned = false;  // ✅ 중복 방지

    void Start()
    {
        if (hasSpawned) return;  // 이미 실행됐으면 스킵

        SpawnWaveLine();
        hasSpawned = true;
    }

    void SpawnWaveLine()
    {
        // 왼쪽
        for (int i = 1; i <= countLeft; i++)
        {
            Vector3 pos = transform.position + new Vector3(-i * spacingX, 0, 0);
            GameObject clone = Instantiate(gameObject, pos, transform.rotation, transform.parent);
            DestroyImmediate(clone.GetComponent<WaveLineSpawner>());  // 복제본 스크립트 제거
        }

        // 오른쪽
        for (int i = 1; i <= countRight; i++)
        {
            Vector3 pos = transform.position + new Vector3(i * spacingX, 0, 0);
            GameObject clone = Instantiate(gameObject, pos, transform.rotation, transform.parent);
            DestroyImmediate(clone.GetComponent<WaveLineSpawner>());  // 복제본 스크립트 제거
        }

        Debug.Log($"✅ {countLeft + countRight + 1}개 Wave라인 생성 완료!");
    }
}
