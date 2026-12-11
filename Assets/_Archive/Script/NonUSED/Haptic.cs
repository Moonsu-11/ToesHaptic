//using UnityEngine;

//public class Haptic : MonoBehaviour
//{
//    [Header("진동 설정")]
//    public float maxIntensity = 1.0f; // 최대 진동 강도 (0~1)
//    public float minIntensity = 0.1f; // 최소 진동 강도
//    public float maxPenetrationDepth = 0.3f; // 최대 침투 깊이 (미터 단위)

//    private void OnTriggerStay(Collider other)
//    {
//        // 1. 물체 표면에서 손까지의 거리 계산
//        Vector3 closestPoint = other.ClosestPoint(transform.position);
//        float penetrationDepth = Vector3.Distance(closestPoint, transform.position);

//        // 2. 침투 깊기에 따른 진동 강도 계산
//        float intensity = Mathf.Lerp(minIntensity, maxIntensity, penetrationDepth / maxPenetrationDepth);
//        intensity = Mathf.Clamp(intensity, minIntensity, maxIntensity);

//        // 3. 콘솔에 강도 출력 (Format: "VIBRATION: 0.75")
//        Debug.Log($"VIBRATION: {intensity.ToString("0.00")}");
//        print($"VIBRATION: {intensity.ToString("0.00")}");
//    }

//    private void OnTriggerExit(Collider other)
//    {
//        // 4. 충돌 종료 시 0 출력
//        Debug.Log("VIBRATION: 0.00");
//    }
//}