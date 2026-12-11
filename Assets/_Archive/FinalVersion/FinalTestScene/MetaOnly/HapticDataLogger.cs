using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Unity에서 생성된 최종 명령 시퀀스를 기록합니다. 신호를 재계산하지 않습니다.
/// 사용: Dispatcher의 hapticLogger 슬롯에 연결하고 LogHapticEvent를 호출하세요.
/// Timestamp는 기록 시작 후 실제 경과 시간(초)입니다.
/// 기록은 Arduino 수신/실제 진동 측정 시각을 의미하지 않습니다.
/// 모든 공개 함수는 Unity 메인 스레드에서 호출하세요.
/// </summary>
[DefaultExecutionOrder(-1000)]
public sealed class HapticDataLogger : MonoBehaviour
{
    [Tooltip("Play 시작 시 자동 기록. 수동 시작하려면 해제하세요.")]
    public bool recordOnStart = true;

    [Tooltip("파일 이름에 들어갈 촬영 구분 이름")]
    public string takeName = "ToesHaptic_Slow";

    [Tooltip("인자에서 생략했을 때 사용하는 조건/재질 이름")]
    public string conditionName = "ToesHaptic";
    public string materialName = "Unknown";

    public bool IsRecording { get { return writer != null; } }
    public string OutputPath { get; private set; }
    public double RecordingTime
    {
        get { return IsRecording ? Time.realtimeSinceStartupAsDouble - startedAt : 0.0; }
    }

    private StreamWriter writer;
    private StreamWriter markerWriter;
    private double startedAt;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private void Start()
    {
        if (recordOnStart) StartRecording();
    }

    [ContextMenu("Start Recording")]
    public void StartRecording()
    {
        if (IsRecording) return;
        try
        {
            string folder = Path.Combine(Application.persistentDataPath, "HapticLogs");
            Directory.CreateDirectory(folder);
            string safeName = takeName ?? "Take";
            foreach (char c in Path.GetInvalidFileNameChars())
                safeName = safeName.Replace(c, '_');
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "Take";
            string stem = safeName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", Inv)
                + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            OutputPath = Path.Combine(folder, stem + ".csv");
            writer = new StreamWriter(OutputPath, false, new UTF8Encoding(true));
            markerWriter = new StreamWriter(Path.Combine(folder, stem + "_markers.csv"),
                false, new UTF8Encoding(true));
            writer.AutoFlush = true;
            markerWriter.AutoFlush = true;
            // 앞의 네 열은 기존 Base_Stone.txt 형식을 유지합니다.
            writer.WriteLine("Timestamp,Condition,ToeId,PatternSequence,DeltaTimeMs,Material,Frame,RecordType");
            markerWriter.WriteLine("Timestamp,Label,Frame");
            startedAt = Time.realtimeSinceStartupAsDouble;
            MarkSync("RECORDING_START");
            Debug.Log("[HapticLogger] 기록 시작: " + OutputPath, this);
        }
        catch (Exception ex)
        {
            CloseFiles();
            Debug.LogError("[HapticLogger] 기록 시작 실패: " + ex.Message, this);
        }
    }

    // 기존 3인자 호출도 지원합니다. 재질/간격까지 남기려면 5인자를 사용하세요.
    public void LogHapticEvent(char toeId, string condition, int[] finalCommands,
        string material = null, int sampleIntervalMs = 25)
    {
        string recordedCondition = condition == "Ours_Full" ? "ToesHaptic" : condition;
        LogSequence(toeId, finalCommands, recordedCondition, material, sampleIntervalMs);
    }

    /// <summary>
    /// 공통 감쇠/반올림까지 끝난 실제 전송값을 넘기세요.
    /// toeId: a~j, sampleIntervalMs: 실제 패킷의 샘플 간격(기본 25ms).
    /// Dispatcher에서 생성 직후 호출하는 기록입니다. 전송 성공 여부는 확인하지 않습니다.
    /// </summary>
    public void LogSequence(char toeId, IList<int> finalCommands,
        string condition = null, string material = null,
        int sampleIntervalMs = 25, double? sentAtSeconds = null)
    {
        if (!IsRecording) return;
        double timestamp = sentAtSeconds ?? RecordingTime;
        if (toeId < 'a' || toeId > 'j' || finalCommands == null || finalCommands.Count == 0
            || sampleIntervalMs <= 0 || double.IsNaN(timestamp)
            || double.IsInfinity(timestamp) || timestamp < 0)
        {
            Debug.LogError("[HapticLogger] 채널, 시퀀스, 시간 또는 간격이 잘못되었습니다.", this);
            return;
        }
        var sequence = new StringBuilder();
        for (int i = 0; i < finalCommands.Count; i++)
        {
            int value = finalCommands[i];
            if (value < 0 || value > 255)
            {
                Debug.LogError("[HapticLogger] 전송값이 0~255 범위를 벗어났습니다. 기록을 생략합니다.", this);
                return;
            }
            if (i > 0) sequence.Append('|');
            sequence.Append(value.ToString(Inv));
        }
        try
        {
            writer.WriteLine(timestamp.ToString("F6", Inv) + ","
                + Csv(condition ?? conditionName) + "," + toeId + "," + sequence + ","
                + sampleIntervalMs.ToString(Inv) + "," + Csv(material ?? materialName)
                + "," + Time.frameCount.ToString(Inv) + ",GeneratedCommand");
        }
        catch (Exception ex)
        {
            Debug.LogError("[HapticLogger] 기록 실패: " + ex.Message, this);
            CloseFiles();
        }
    }

    // 영상에서도 확인 가능한 동작/표시와 동시에 호출하면 편집 시 정렬 기준이 됩니다.
    // 이 함수 자체는 영상이나 화면 표시를 생성하지 않습니다.
    public void MarkSync(string label)
    {
        if (!IsRecording || markerWriter == null) return;
        try
        {
            markerWriter.WriteLine(RecordingTime.ToString("F6", Inv) + ","
                + Csv(label) + "," + Time.frameCount.ToString(Inv));
        }
        catch (Exception ex)
        {
            Debug.LogError("[HapticLogger] 마커 기록 실패: " + ex.Message, this);
            CloseFiles();
        }
    }

    [ContextMenu("Mark Sync")]
    private void MarkSyncFromInspector() { MarkSync("SYNC"); }

    [ContextMenu("Stop Recording")]
    public void StopRecording()
    {
        if (!IsRecording) return;
        MarkSync("RECORDING_STOP");
        CloseFiles();
        Debug.Log("[HapticLogger] 기록 종료: " + OutputPath, this);
    }

    private void OnDisable() { StopRecording(); }
    private void OnApplicationQuit() { StopRecording(); }

    private void CloseFiles()
    {
        if (writer != null) { try { writer.Dispose(); } catch (IOException) { } writer = null; }
        if (markerWriter != null) { try { markerWriter.Dispose(); } catch (IOException) { } markerWriter = null; }
    }

    private static string Csv(string value)
    {
        return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    }
}
