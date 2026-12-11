using Valve.VR;
using UnityEngine;

public class PrintDeviceIndex : MonoBehaviour
{
    void Start()
    {
        var trackedObj = GetComponent<SteamVR_TrackedObject>();
        Debug.Log("Device Index: " + trackedObj.index);
    }
}
