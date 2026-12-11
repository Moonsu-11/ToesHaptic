using UnityEngine;

[RequireComponent(typeof(OVRCameraRig))]
public class ControllerHeightOnly : MonoBehaviour
{
    public float heightSpeed = 0.5f;

    private OVRCameraRig rig;
    private float targetHeadY;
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

        float input = 0f;

        // 오른쪽 B: 상승
        if (OVRInput.Get(OVRInput.RawButton.B))
            input += 1f;

        // 오른쪽 A: 하강
        if (OVRInput.Get(OVRInput.RawButton.A))
            input -= 1f;

        // 목표 높이는 버튼 입력으로만 변경
        targetHeadY += input * heightSpeed * Time.unscaledDeltaTime;
    }

    private void OnAnchorsUpdated(OVRCameraRig updatedRig)
    {
        if (updatedRig.centerEyeAnchor == null)
            return;

        if (!initialized)
        {
            targetHeadY = updatedRig.centerEyeAnchor.position.y;
            initialized = true;
        }

        ApplyHeight();
    }

    private void LateUpdate()
    {
        if (initialized)
            ApplyHeight();
    }

    private void ApplyHeight()
    {
        // 실제 시점과 목표 높이의 차이를 Rig 이동으로 상쇄
        float correction =
            targetHeadY - rig.centerEyeAnchor.position.y;

        Vector3 position = transform.position;
        position.y += correction;
        transform.position = position;
    }
}