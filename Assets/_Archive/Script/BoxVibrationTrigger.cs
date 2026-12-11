//using System.Collections.Generic;
//using System.Linq;
//using UnityEngine;

//public class BoxVibrationTrigger : MonoBehaviour
//{
//    public BoxVibrationManager hapticManager;
//    public char motorChar = 'a';   // 이 발가락에 대응하는 모터 문자

//    //private void OnTriggerEnter(Collider other)
//    //{
//    //    if (hapticManager == null)
//    //    {
//    //        Debug.LogWarning("[Toe] HapticManager not assigned");
//    //        return;
//    //    }

//    //    string tag = other.tag;   // 바닥/오브젝트의 태그

//    //    // 환경 태그들만 처리
//    //    if (tag == "Grass" || tag == "Wave" || tag == "Stone" || tag == "Fish")
//    //    {
//    //        var motors = new List<char> { motorChar };
//    //        hapticManager.SendHapticCommand(tag, motors);
//    //        Debug.Log($"[Toe] {gameObject.name} hit {tag}, motor {motorChar}");
//    //    }
//    //    else
//    //    {
//    //        // 필요 없으면 이 로그는 지워도 됨
//    //        Debug.Log($"[Toe] Hit unknown tag {tag}");
//    //    }
//    //}
//    // 기존 OnTriggerEnter 👇 → 👇 이걸로 교체
//    [Header("TEST Toggle")]
//    public bool useProcedural = true;  // Inspector에서 true/false 전환

//    private void OnTriggerEnter(Collider other)  // 👈 다시 Trigger!
//    {
//        if (hapticManager == null)
//        {
//            Debug.LogWarning("[Toe] HapticManager null");
//            return;
//        }

//        string tag = other.tag;
//        if (!new[] { "Grass", "Wave", "Stone", "Fish" }.Contains(tag)) return;

//        List<char> motors = new() { motorChar };

//        if (useProcedural)
//        {
//            // 🔥 절차적 (Collider용 임시 버전)
//            int toeIndex = motorChar - 'a';
//            float v_toe = ToeVelocityTracker.Instance.toeVelocities[toeIndex];

//            var calc = FindObjectOfType<ProceduralHapticCalculator>();
//            // 임시: relVel 없으니 1.5f 고정
//            int[] levels = new int[20];
//            for (int i = 0; i < 20; i++)
//            {
//                float t = i * 0.025f;
//                float intensity = 128 + 80 * Mathf.Sin(2 * Mathf.PI * 80 * t) * (v_toe > 0.5f ? 1.2f : 0.8f);
//                levels[i] = (int)Mathf.Clamp(intensity, 0, 255);
//            }

//            hapticManager.SendProceduralCommand(levels, 25, motors);
//            Debug.Log($"[PROC {motorChar}] {tag} V={v_toe:F1} levels=20");
//        }
//        else
//        {
//            // 기존 고정
//            hapticManager.SendHapticCommand(tag, motors);
//            Debug.Log($"[FIXED {motorChar}] {tag}");
//        }
//    }

//}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BoxVibrationTrigger : MonoBehaviour
{
    public BoxVibrationManager hapticManager;
    public char motorChar = 'a';

    [Header("Mode Toggle")]
    public bool useProcedural = true;

    [Header("Send Rate")]
    public float sendInterval = 0.10f; // 10Hz로 갱신 전송
    private float _nextSendTime = 0f;

    private bool _isContacting = false;
    private string _currentTag = null;

    // 캐싱 (FindObjectOfType 금지)
    private ProceduralHapticCalculator _calc;

    private void Awake()
    {
        _calc = FindObjectOfType<ProceduralHapticCalculator>();
    }

    private bool IsEnvTag(string tag)
        => new[] { "Grass", "Wave", "Stone", "Fish" }.Contains(tag);

    private void OnTriggerEnter(Collider other)
    {
        if (hapticManager == null) { Debug.LogWarning("[Toe] HapticManager null"); return; }
        if (!IsEnvTag(other.tag)) return;

        _isContacting = true;
        _currentTag = other.tag;
        _nextSendTime = Time.time; // 즉시 1회 전송 허용
    }

    private void OnTriggerStay(Collider other)
    {
        if (hapticManager == null) return;
        if (!_isContacting) return;
        if (!IsEnvTag(other.tag)) return;

        // 같은 태그 유지 (다른 태그로 바뀌면 업데이트)
        _currentTag = other.tag;

        if (Time.time < _nextSendTime) return;
        _nextSendTime = Time.time + sendInterval;

        var motors = new List<char> { motorChar };

        if (!useProcedural)
        {
            hapticManager.SendHapticCommand(_currentTag, motors);
            Debug.Log($"[FIXED {motorChar}] {_currentTag}");
            return;
        }

        // ===== 절차적 (임시) =====
        int toeIndex = motorChar - 'a';

        float v_toe = 0f;
        if (ToeVelocityTracker.Instance != null &&
            ToeVelocityTracker.Instance.toeVelocities != null &&
            toeIndex >= 0 && toeIndex < ToeVelocityTracker.Instance.toeVelocities.Length)
        {
            v_toe = ToeVelocityTracker.Instance.toeVelocities[toeIndex];
        }

        // TODO: 여기서 _calc를 이용해 G(t), Tm(t), Im(t) 기반으로 levels 생성하도록 교체하면 됨
        int steps = 20;
        int[] levels = new int[steps];
        float f = (_currentTag == "Stone") ? 120f : (_currentTag == "Grass" ? 70f : 90f); // 임시
        float amp = Mathf.Clamp01(v_toe / 1.5f); // 임시 스케일

        for (int i = 0; i < steps; i++)
        {
            float t = i * 0.025f;
            float s = Mathf.Sin(2f * Mathf.PI * f * t);
            float intensity = 128f + 100f * s * amp;
            levels[i] = Mathf.Clamp(Mathf.RoundToInt(intensity), 0, 255);
        }

        hapticManager.SendProceduralCommand(levels, 25, motors);
        Debug.Log($"[PROC {motorChar}] {_currentTag} V={v_toe:F2}");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsEnvTag(other.tag)) return;

        _isContacting = false;
        _currentTag = null;

        // 발 떼면 즉시 stop (0레벨)
        var motors = new List<char> { motorChar };
        hapticManager.SendProceduralCommand(new int[] { 0 }, 10, motors);
        Debug.Log($"[STOP {motorChar}]");
    }
}

