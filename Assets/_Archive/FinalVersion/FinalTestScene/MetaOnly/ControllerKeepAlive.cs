using UnityEngine;

public class ControllerKeepAlive : MonoBehaviour
{
    void Update()
    {
        // 0의 강도로 진동 신호를 보내서 컨트롤러를 '깨어 있는 상태'로 유지합니다.
        // 왼쪽 컨트롤러 (LTouch)
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);

        // 오른쪽 컨트롤러 (RTouch)
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.RTouch);
    }
}