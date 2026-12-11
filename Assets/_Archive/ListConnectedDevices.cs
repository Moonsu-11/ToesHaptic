using UnityEngine;
using Valve.VR;

public class SteamVRDeviceLister : MonoBehaviour
{
    void Start()
    {
        var system = OpenVR.System;
        if (system == null)
        {
            Debug.LogError("OpenVR system is not initialized.");
            return;
        }

        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            if (!system.IsTrackedDeviceConnected(i))
                continue;

            ETrackedDeviceClass deviceClass = system.GetTrackedDeviceClass(i);
            if (deviceClass == ETrackedDeviceClass.Invalid)
                continue;

            // 장치 이름 가져오기
            var error = ETrackedPropertyError.TrackedProp_Success;
            var capacity = system.GetStringTrackedDeviceProperty(i, ETrackedDeviceProperty.Prop_RenderModelName_String, null, 0, ref error);
            var nameBuilder = new System.Text.StringBuilder((int)capacity);
            system.GetStringTrackedDeviceProperty(i, ETrackedDeviceProperty.Prop_RenderModelName_String, nameBuilder, capacity, ref error);
            string deviceName = nameBuilder.ToString();

            Debug.Log($"Device {i} - Type: {deviceClass} / Connected: true / Name: {deviceName}");
        }
    }
}
