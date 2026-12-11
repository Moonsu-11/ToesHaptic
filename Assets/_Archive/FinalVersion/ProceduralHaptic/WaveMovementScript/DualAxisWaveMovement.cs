////using UnityEngine;

////public class DualAxisWaveMovement : MonoBehaviour
////{
////    [Header("Y축 사인파")]
////    public float minY = -9f;
////    public float maxY = -8.5f;
////    public float speedY = 1f;

////    [Header("Z축 사인파")]
////    public float minZ = 9f;
////    public float maxZ = 11f;
////    public float speedZ = 1f;
////    public float phaseOffsetZ = 0f;  // Z 위상차 (0~2π)

////    private Vector3 startPos;
////    private float midY, rangeY;
////    private float midZ, rangeZ;

////    void Start()
////    {
////        startPos = transform.position;
////        midY = (minY + maxY) / 2f;
////        rangeY = (maxY - minY) / 2f;
////        midZ = (minZ + maxZ) / 2f;
////        rangeZ = (maxZ - minZ) / 2f;
////    }

////    void Update()
////    {
////        float time = Time.time;

////        // Y 사인파
////        float sinY = Mathf.Sin(time * speedY);
////        float newY = midY + sinY * rangeY;

////        // Z 사인파 (위상차 적용)
////        float sinZ = Mathf.Sin(time * speedZ + phaseOffsetZ);
////        float newZ = midZ + sinZ * rangeZ;

////        transform.position = new Vector3(startPos.x, newY, newZ);
////    }
////}

//using UnityEngine;

//public class DualAxisWaveMovement : MonoBehaviour
//{
//    [Header("Y축 범위")]
//    public float minY = -9f;
//    public float maxY = -8.5f;
//    public float cycleTimeY = 2f; // 한 왕복 시간

//    [Header("Z축 범위")]
//    public float minZ = 9f;
//    public float maxZ = 11f;
//    public float cycleTimeZ = 2f;

//    [Header("속도 프로파일 (0~1)")]
//    public AnimationCurve speedProfile = AnimationCurve.EaseInOut(0, 0, 1, 1);
//    // 가운데 빠르고 끝에서 느리게

//    private Vector3 startPos;
//    private float tY = 0f;
//    private float tZ = 0f;
//    private bool forwardY = true;
//    private bool forwardZ = true;

//    void Start()
//    {
//        startPos = transform.position;
//    }

//    void Update()
//    {
//        float dt = Time.deltaTime;

//        // --- Y축 ---
//        float deltaY = dt / cycleTimeY;
//        tY += (forwardY ? deltaY : -deltaY);

//        if (tY >= 1f) { tY = 1f; forwardY = false; }
//        if (tY <= 0f) { tY = 0f; forwardY = true; }

//        float easedY = speedProfile.Evaluate(tY);
//        float newY = Mathf.Lerp(minY, maxY, easedY);

//        // --- Z축 ---
//        float deltaZ = dt / cycleTimeZ;
//        tZ += (forwardZ ? deltaZ : -deltaZ);

//        if (tZ >= 1f) { tZ = 1f; forwardZ = false; }
//        if (tZ <= 0f) { tZ = 0f; forwardZ = true; }

//        float easedZ = speedProfile.Evaluate(tZ);
//        float newZ = Mathf.Lerp(minZ, maxZ, easedZ);

//        transform.position = new Vector3(startPos.x, newY, newZ);
//    }
//}


using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DualAxisWaveMovement : MonoBehaviour
{
    [Header("Y축 사인파")]
    public float minY = -9f;
    public float maxY = -8.5f;
    public float speedY = 1f;

    [Header("Z축 사인파")]
    public float minZ = 9f;
    public float maxZ = 11f;
    public float speedZ = 1f;
    public float phaseOffsetZ = 0f;

    private Rigidbody rb;

    private Vector3 startPos;
    private float midY, rangeY;
    private float midZ, rangeZ;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        startPos = rb.position; // ✅ Rigidbody 기준
        midY = (minY + maxY) / 2f;
        rangeY = (maxY - minY) / 2f;
        midZ = (minZ + maxZ) / 2f;
        rangeZ = (maxZ - minZ) / 2f;
    }

    void FixedUpdate()
    {
        // ✅ 물리 업데이트 시간 기반
        float time = Time.time;

        float newY = midY + Mathf.Sin(time * speedY) * rangeY;
        float newZ = midZ + Mathf.Sin(time * speedZ + phaseOffsetZ) * rangeZ;

        Vector3 targetPos = new Vector3(startPos.x, newY, newZ);

        // ✅ transform.position 대신 MovePosition
        rb.MovePosition(targetPos);
    }
}
