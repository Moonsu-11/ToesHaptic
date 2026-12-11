using UnityEngine;
using System;
using System.Collections.Generic;
using ArduinoBluetoothAPI;

// ✅ 이 파일 하나만 있으면 됨: Base + Sender
public abstract class BaseBluetoothHapticManager : MonoBehaviour
{
    [Header("HC-05 블루투스")]
    public string hc05DeviceName = "HC-05";

    [Header("Auto Reconnect")]
    public bool autoReconnect = true;
    public float reconnectIntervalSec = 1.0f;

    protected static BluetoothHelper s_bt;
    protected static string s_deviceName;
    protected static bool s_isConnecting;
    protected static float s_nextReconnectTime;

    protected virtual void Start()
    {
        EnsureConnected();
    }

    protected virtual void Update()
    {
        if (!autoReconnect) return;
        if (IsConnected()) return;

        if (Time.time >= s_nextReconnectTime)
        {
            EnsureConnected();
            s_nextReconnectTime = Time.time + Mathf.Max(0.2f, reconnectIntervalSec);
        }
    }

    public bool IsConnected()
    {
        try { return (s_bt != null && s_bt.isConnected()); }
        catch { return false; }
    }

    protected void EnsureConnected()
    {
        if (IsConnected()) return;
        if (s_isConnecting) return;

        s_isConnecting = true;

        try
        {
            if (s_bt == null || s_deviceName != hc05DeviceName)
            {
                s_deviceName = hc05DeviceName;
                s_bt = BluetoothHelper.GetInstance(hc05DeviceName);
                s_bt.setTerminatorBasedStream("\n");
            }

            try { s_bt.OnConnected -= OnBluetoothConnected; } catch { }
            try { s_bt.OnConnectionFailed -= OnBluetoothFailed; } catch { }

            s_bt.OnConnected += OnBluetoothConnected;
            s_bt.OnConnectionFailed += OnBluetoothFailed;

            s_bt.Connect();
            Debug.Log($"[HC05] Connecting... device={hc05DeviceName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[HC05] Connect error: {e.Message}");
            s_isConnecting = false;
        }
    }

    private void OnBluetoothConnected(BluetoothHelper helper)
    {
        try { helper.StartListening(); } catch { }
        Debug.Log($"[HC05 ✅] Connected: {s_deviceName}");
        s_isConnecting = false;
    }

    private void OnBluetoothFailed(BluetoothHelper helper)
    {
        Debug.LogError($"[HC05 ❌] Connection failed: {s_deviceName}");
        s_isConnecting = false;
        s_nextReconnectTime = Time.time + Mathf.Max(0.2f, reconnectIntervalSec);
    }

    // ✅ RAW 전송 (batched 한 줄)
    public void SendRaw(string messageWithNewline)
    {
        if (!IsConnected())
        {
            Debug.LogWarning("[HC05] Not connected");
            return;
        }

        if (!messageWithNewline.EndsWith("\n")) messageWithNewline += "\n";
        s_bt.SendData(messageWithNewline);
        Debug.Log($"[HC05 → Arduino][RAW] {messageWithNewline.Trim()}");
    }

    public abstract void TriggerSurfaceHaptic(string surfaceTag, List<char> motorIds);
}

public class BluetoothSenderManager : BaseBluetoothHapticManager
{
    public override void TriggerSurfaceHaptic(string surfaceTag, List<char> motorIds)
    {
        Debug.LogWarning("[BluetoothSenderManager] Sender-only. TriggerSurfaceHaptic should not be called.");
    }
}