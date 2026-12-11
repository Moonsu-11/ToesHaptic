using UnityEngine;

public class ToeVelocityTracker : MonoBehaviour
{
    public static ToeVelocityTracker Instance;
    public float[] toeVelocities = new float[10];  // a=0, b=1, ..., j=9

    [Header("발가락 오브젝트 배열 (Inspector에 드래그)")]
    public GameObject[] toeObjects;  // 10개 발가락 GameObject 끌어다 놓기

    private Vector3[] lastPositions;

    void Awake() { Instance = this; }
    void Start()
    {
        lastPositions = new Vector3[10];
        for (int i = 0; i < 10; i++) lastPositions[i] = toeObjects[i].transform.position;
    }

    void Update()
    {
        for (int i = 0; i < 10; i++)
        {
            if (toeObjects[i] == null) continue;
            float deltaDist = Vector3.Distance(toeObjects[i].transform.position, lastPositions[i]) / Time.deltaTime;
            toeVelocities[i] = Mathf.Clamp(deltaDist, 0f, 5f);  // 0~5m/s 제한
            lastPositions[i] = toeObjects[i].transform.position;
        }

        // 🔥 테스트용: F1 누르면 모든 속도 출력
        if (Input.GetKeyDown(KeyCode.F1))
        {
            string log = "Toe Velocities: ";
            for (int i = 0; i < 10; i++)
            {
                log += $"[{i}:{toeVelocities[i]:F2}] ";
            }
            Debug.Log(log);
        }
    }
}
