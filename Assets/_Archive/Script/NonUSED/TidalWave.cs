using UnityEngine;

public class TidalWave : MonoBehaviour
{
    public float baseLength = 5f;      // 기본 해안선 위치(z방향 Plane Scale)
    public float amplitude = 2f;       // 움직임 폭 (진폭)
    public float speed = 1f;           // 파도 움직임 속도

    private Vector3 originalScale;
    private Vector3 originalPosition;

    void Start()
    {
        originalScale = transform.localScale;
        originalPosition = transform.position;
    }

    void Update()
    {
        float offset = amplitude * Mathf.Sin(Time.time * speed);

        // z축 (또는 x축) 스케일과 포지션을 함께 조절해 밀려들기/빠지기 표현
        transform.localScale = new Vector3(
            originalScale.x,
            originalScale.y,
            baseLength + offset
        );

        transform.position = new Vector3(
            originalPosition.x,
            originalPosition.y,
            originalPosition.z - offset / 2f // 경계가 한 방향으로 이동하게 보정
        );
    }
}

