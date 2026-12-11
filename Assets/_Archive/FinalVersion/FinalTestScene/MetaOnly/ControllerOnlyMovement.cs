using UnityEngine;

[RequireComponent(typeof(OVRCameraRig))]
public class ControllerOnlyMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 1.0f;
    public float verticalSpeed = 0.5f;
    public float turnSpeed = 60f;

    [Range(0f, 0.9f)]
    public float deadZone = 0.2f;

    private OVRCameraRig rig;

    // 컨트롤러 입력으로만 변경하는 목표 시점 위치와 방향
    private Vector3 targetHeadPosition;
    private float targetYaw;
    private bool initialized;

    private void Awake()
    {
        rig = GetComponent<OVRCameraRig>();
    }

    private void OnEnable()
    {
        initialized = false;
        rig.UpdatedAnchors += OnAnchorsUpdated;
    }

    private void OnDisable()
    {
        if (rig != null)
            rig.UpdatedAnchors -= OnAnchorsUpdated;
    }

    private void Update()
    {
        if (!initialized)
            return;

        float dt = Time.unscaledDeltaTime;

        Vector2 leftStick = ApplyDeadZone(
            OVRInput.Get(
                OVRInput.Axis2D.PrimaryThumbstick,
                OVRInput.Controller.LTouch));

        Vector2 rightStick = ApplyDeadZone(
            OVRInput.Get(
                OVRInput.Axis2D.PrimaryThumbstick,
                OVRInput.Controller.RTouch));

        // 왼쪽 스틱 좌우: 월드 Y축 회전
        targetYaw += leftStick.x * turnSpeed * dt;

        // 오른쪽 스틱: 몸의 방향을 기준으로 XZ 이동
        // 고개를 숙여도 위아래로 이동하지 않음
        Quaternion yawRotation =
            Quaternion.Euler(0f, targetYaw, 0f);

        Vector3 horizontalMovement =
            yawRotation *
            new Vector3(rightStick.x, 0f, rightStick.y);

        targetHeadPosition += horizontalMovement * moveSpeed * dt;

        // 오른쪽 B 버튼: 상승
        if (OVRInput.Get(
            OVRInput.Button.Two,
            OVRInput.Controller.RTouch))
        {
            targetHeadPosition.y += verticalSpeed * dt;
        }

        // 오른쪽 A 버튼: 하강
        if (OVRInput.Get(
            OVRInput.Button.One,
            OVRInput.Controller.RTouch))
        {
            targetHeadPosition.y -= verticalSpeed * dt;
        }

        ApplyControlledPose();
    }

    private void OnAnchorsUpdated(OVRCameraRig updatedRig)
    {
        if (updatedRig.centerEyeAnchor == null)
            return;

        if (!initialized)
        {
            // 최초 추적 위치를 시작 위치로 사용
            targetHeadPosition =
                updatedRig.centerEyeAnchor.position;

            targetYaw = transform.eulerAngles.y;
            initialized = true;
        }

        ApplyControlledPose();
    }

    private void LateUpdate()
    {
        if (initialized)
            ApplyControlledPose();
    }

    private void ApplyControlledPose()
    {
        // Rig 회전은 스틱으로 지정한 Y축 회전만 적용
        transform.rotation =
            Quaternion.Euler(0f, targetYaw, 0f);

        // 실제 머리의 XYZ 이동을 Rig의 반대 이동으로 상쇄
        // 시점은 컨트롤러로 지정한 위치에 유지
        Vector3 correction =
            targetHeadPosition - rig.centerEyeAnchor.position;

        transform.position += correction;
    }

    private Vector2 ApplyDeadZone(Vector2 value)
    {
        float magnitude = value.magnitude;

        if (magnitude <= deadZone)
            return Vector2.zero;

        float scaledMagnitude =
            Mathf.InverseLerp(deadZone, 1f, magnitude);

        return value.normalized * scaledMagnitude;
    }
}