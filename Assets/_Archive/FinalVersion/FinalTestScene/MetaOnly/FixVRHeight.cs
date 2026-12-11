using UnityEngine;

[RequireComponent(typeof(OVRCameraRig))]
public class FixVRHeight : MonoBehaviour
{
    private OVRCameraRig rig;
    private float fixedHeadY;
    private bool heightCaptured;

    private void Awake()
    {
        rig = GetComponent<OVRCameraRig>();
    }

    private void OnEnable()
    {
        heightCaptured = false;
        rig.UpdatedAnchors += FixHeight;
    }

    private void OnDisable()
    {
        if (rig != null)
            rig.UpdatedAnchors -= FixHeight;
    }

    private void FixHeight(OVRCameraRig updatedRig)
    {
        Transform head = updatedRig.centerEyeAnchor;

        if (head == null)
            return;

        // 처음 추적된 시점의 월드 높이를 기준으로 저장.
        if (!heightCaptured)
        {
            fixedHeadY = head.position.y;
            heightCaptured = true;
        }

        // 머리 높이 변화만큼 Rig 전체를 반대 방향으로 보정.
        Vector3 position = transform.position;
        position.y += fixedHeadY - head.position.y;
        transform.position = position;
    }

    [ContextMenu("Reset Height Reference")]
    public void ResetHeightReference()
    {
        heightCaptured = false;
    }
}