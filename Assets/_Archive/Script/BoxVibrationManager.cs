using UnityEngine;
using System;
using System.Collections.Generic;
using ArduinoBluetoothAPI;

public class BoxVibrationManager : MonoBehaviour
{
    [Header("Bluetooth Settings")]
    public string deviceName = "HC-05";   // HC-05 이름

    private BluetoothHelper bluetoothHelper;

    [System.Serializable]
    public class HapticPattern
    {
        public string tag;      // "Grass", "Wave", "Stone", "Fish" 등
        public int[] levels;    // 0~255 배열
        public int stepDelay;   // ms
    }

    [Header("Patterns per Tag")]
    public List<HapticPattern> patterns;

    void Start()
    {
        try
        {
            bluetoothHelper = BluetoothHelper.GetInstance(deviceName);
            bluetoothHelper.OnConnected += OnConnected;
            bluetoothHelper.OnConnectionFailed += OnConnectionFailed;

            // '\n' 기준 스트림
            bluetoothHelper.setTerminatorBasedStream("\n");
            bluetoothHelper.Connect();
        }
        catch (Exception e)
        {
            Debug.LogError("[BT] Init failed: " + e.Message);
        }
    }

    private void OnConnected(BluetoothHelper helper)
    {
        helper.StartListening();
        Debug.Log("[BT] Connected and listening.");
    }

    private void OnConnectionFailed(BluetoothHelper helper)
    {
        Debug.LogError("[BT] Connection failed.");
    }

    public void SendHapticCommand(string tag, List<char> motorChars)
    {
        if (bluetoothHelper == null || !bluetoothHelper.isConnected())
        {
            Debug.LogWarning("[BT] Not connected.");
            return;
        }

        var pattern = patterns.Find(p => p.tag == tag);
        if (pattern == null)
        {
            Debug.LogWarning($"[BT] No pattern for tag {tag}");
            return;
        }
        if (motorChars == null || motorChars.Count == 0)
        {
            Debug.LogWarning("[BT] motorChars empty");
            return;
        }

        // 0~255 클램프
        for (int i = 0; i < pattern.levels.Length; i++)
            pattern.levels[i] = Mathf.Clamp(pattern.levels[i], 0, 255);

        string levelsStr = string.Join(",", pattern.levels);
        string stepDelayStr = pattern.stepDelay.ToString();
        string motorsStr = string.Join(",", motorChars);

        // 아두이노에서 쓰는 포맷에 맞게: levels|stepDelay|motorChars\n
        string msg = $"{levelsStr}|{stepDelayStr}|{motorsStr}\n";

        bluetoothHelper.SendData(msg);
        Debug.Log("[BT] Sent: " + msg.Trim());
    }

    private void OnDestroy()
    {
        if (bluetoothHelper != null)
        {
            bluetoothHelper.Disconnect();
            Debug.Log("[BT] Disconnected.");
        }
    }

    // 기존 클래스 끝에 👇
    public void SendProceduralCommand(int[] levels, int stepDelay, List<char> motorChars)
    {
        string levelsStr = string.Join(",", levels);
        string motorsStr = string.Join(",", motorChars);
        string msg = $"{levelsStr}|{stepDelay}|{motorsStr}\n";
        if (bluetoothHelper?.isConnected() ?? false)
        {
            bluetoothHelper.SendData(msg);
            Debug.Log($"[BT] Procedural Sent: {levels.Length} steps to {motorsStr}");
        }
    }
}