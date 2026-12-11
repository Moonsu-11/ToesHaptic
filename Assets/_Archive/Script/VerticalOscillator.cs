using UnityEngine;

public class VerticalOscillator : MonoBehaviour
{
    public float minY = -9f;
    public float maxY = -8.5f;
    public float speed = 1f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        float range = (maxY - minY) / 2f;
        float midY = (maxY + minY) / 2f;

        // 시간에 따라 -1 ~ 1 사이 sine값 생성
        float sinValue = Mathf.Sin(Time.time * speed);

        // 중간값 기준으로 sine파를 y 위치로 변환
        float newY = midY + sinValue * range;

        transform.position = new Vector3(startPos.x, newY, startPos.z);
    }
}
