using UnityEngine;
using System.Collections.Generic;
using System.Text;
using System.Linq;

public class BatchedBluetoothHapticManager : MonoBehaviour
{
    [Header("BT Sender (BluetoothSenderManager 붙은 오브젝트)")]
    public BaseBluetoothHapticManager sender;

    [Header("delay(ms)")]
    public int stepDelayMs = 25;

    private readonly Dictionary<char, string> _seqStrByMotor = new();
    private int _lastFlushFrame = -1;

    private void Awake()
    {
        if (sender == null) sender = GetComponent<BaseBluetoothHapticManager>();
    }

    public void QueueMotorSequence(char motorId, int[] levels)
    {
        if (levels == null || levels.Length == 0) return;
        for (int i = 0; i < levels.Length; i++)
            levels[i] = Mathf.Clamp(levels[i], 0, 255);

        _seqStrByMotor[motorId] = string.Join(",", levels);
    }

    public void QueueSameSequenceForMotors(List<char> motorIds, int[] levels)
    {
        if (motorIds == null || motorIds.Count == 0) return;
        if (levels == null || levels.Length == 0) return;

        for (int i = 0; i < levels.Length; i++)
            levels[i] = Mathf.Clamp(levels[i], 0, 255);

        string seq = string.Join(",", levels);
        foreach (var id in motorIds)
            _seqStrByMotor[id] = seq;
    }

    public void ClearQueue() => _seqStrByMotor.Clear();

    public void FlushNow()
    {
        // 같은 프레임 중복 flush 방지
        if (_lastFlushFrame == Time.frameCount) return;
        _lastFlushFrame = Time.frameCount;

        if (sender == null)
        {
            Debug.LogWarning("[BATCH] sender null");
            return;
        }

        if (_seqStrByMotor.Count == 0) return;

        StringBuilder sb = new StringBuilder(512);
        sb.Append(stepDelayMs);
        sb.Append("|");

        int motorCount = 0;
        foreach (var kv in _seqStrByMotor.OrderBy(k => k.Key))
        {
            if (string.IsNullOrEmpty(kv.Value)) continue;
            sb.Append(kv.Key);
            sb.Append(":");
            sb.Append(kv.Value);
            sb.Append(";");
            motorCount++;
        }

        if (motorCount == 0) return;

        sb.Append("\n");
        sender.SendRaw(sb.ToString());
        Debug.Log($"[HC05 → Arduino][BATCH] {sb.ToString().Trim()}");

        ClearQueue();
    }
}