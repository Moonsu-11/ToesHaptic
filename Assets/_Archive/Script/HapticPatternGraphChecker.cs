//// HapticPatternGraphChecker.cs
//using UnityEngine;
//#if UNITY_EDITOR
//using UnityEditor;
//#endif
//using System.Collections.Generic;

//public class HapticPatternGraphChecker : MonoBehaviour
//{
//    public BoxVibrationManager targetManager;

//    [Header("기본 파라미터")]
//    public string patternTag = "Stone";
//    public float tolerance = 30f;

//    // Stone(임팩트) 파라미터
//    public float stoneV0 = 255f;
//    public float stoneLambda = 0.5f;

//    // Wave(파동, 사인파) 파라미터
//    public float waveA = 127.5f;
//    public float waveF = 0.5f;
//    public float wavePhi = Mathf.PI / 4f;
//    public float waveC = 127.5f;

//    // Grass(변조, 노이즈) 파라미터
//    public float grassBase = 100f;
//    public float grassAMod = 80f;
//    public float grassFMod = 0.1f;

//    // 사용자 추가: 합성패턴 예시
//    public float compM = 2;
//    public float compK1Lambda = 0.8f;
//    public float compA1Init = 0.7f;
//    public float compA1Decay = 0.3f;
//    public float compA2Scale = 0.3f;
//    public float compA2Lambda = 0.5f;
//    public float compK2F = 0.7f;

//    [System.NonSerialized]
//    public List<float> diffs = new List<float>();
//    [System.NonSerialized]
//    public bool isValid = false;
//}

//#if UNITY_EDITOR
//[CustomEditor(typeof(HapticPatternGraphChecker))]
//public class HapticPatternGraphCheckerEditor : Editor
//{
//    public override void OnInspectorGUI()
//    {
//        DrawDefaultInspector();

//        var checker = (HapticPatternGraphChecker)target;
//        if (checker.targetManager == null) return;

//        var pattern = checker.targetManager.patterns.Find(p => p.tag == checker.patternTag);
//        if (pattern == null)
//        {
//            EditorGUILayout.HelpBox("지정한 태그의 패턴이 BoxVibrationManager에 없습니다.", MessageType.Warning);
//            return;
//        }

//        int n = pattern.levels.Length;
//        float[] modelLevels = new float[n];

//        checker.diffs.Clear();
//        checker.isValid = true;

//        EditorGUILayout.Space();
//        EditorGUILayout.LabelField("실측값 vs 모델(선택 공식)", EditorStyles.boldLabel);

//        for (int i = 0; i < n; i++)
//        {
//            float t = i * (pattern.stepDelay * 0.001f); // ms to sec
//            float model = 0f;

//            switch (checker.patternTag.ToLower())
//            {
//                case "stone":
//                    // Exponential decay: V(t) = V0 * exp(-lambda t)
//                    model = checker.stoneV0 * Mathf.Exp(-checker.stoneLambda * t);
//                    break;
//                case "wave":
//                    // Sine wave: V(t) = A * sin(2πft + phi) + C
//                    model = checker.waveA * Mathf.Sin(2 * Mathf.PI * checker.waveF * t + checker.wavePhi) + checker.waveC;
//                    break;
//                case "grass":
//                    // Modulated + noise (no random noise for validation)
//                    model = checker.grassBase + checker.grassAMod * Mathf.Sin(2 * Mathf.PI * checker.grassFMod * t);
//                    break;
//                case "compound":
//                    // Composite (임의 예시): V(t) = a1(t)*k1(t) + a2(t)*k2(t)
//                    float k1 = Mathf.Exp(-checker.compK1Lambda * t);
//                    float k2 = Mathf.Sin(2 * Mathf.PI * checker.compK2F * t);
//                    float a1 = checker.compA1Init * Mathf.Exp(-checker.compA1Decay * t);
//                    float a2 = checker.compA2Scale * (1 - Mathf.Exp(-checker.compA2Lambda * t));
//                    model = a1 * k1 + a2 * k2;
//                    model *= 255f; // 임의로 정규화 (필요시 조정)
//                    break;
//                default:
//                    model = pattern.levels[i];
//                    break;
//            }

//            modelLevels[i] = model;
//            float diff = Mathf.Abs(pattern.levels[i] - model);
//            checker.diffs.Add(diff);

//            EditorGUILayout.LabelField($"Step {i}: 입력 {pattern.levels[i]}, 모델 {model:F1}, diff {diff:F1}");

//            if (diff > checker.tolerance)
//                checker.isValid = false;
//        }

//        EditorGUILayout.Space();
//        if (checker.isValid)
//            EditorGUILayout.HelpBox("패턴 값이 함수와 충분히 일치합니다! (적합)", MessageType.Info);
//        else
//            EditorGUILayout.HelpBox("경고: 일부 패턴 값이 함수와 다릅니다. (적합X)", MessageType.Warning);
//    }
//}
//#endif


using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections.Generic;

// 동적 추천: 첫 입력값과 delay로 다음 step 추천값 산출! (Stone/Wave/Grass 지원)
public class HapticPatternGraphChecker : MonoBehaviour
{
    public BoxVibrationManager targetManager;

    [Header("분석 공통")]
    public string patternTag = "Stone";
    public float tolerance = 30f;
    [Header("PWM 햅틱 유효 범위")]
    public float validMin = 150f;
    public float validMax = 220f;

    [Header("Stone(임팩트) 파라미터")]
    public float defaultLambda = 0.5f; // 감쇠 상수(지수감쇠)

    [Header("Wave(사인파) 파라미터")]
    public float waveA = 40f;
    public float waveF = 0.5f;
    public float wavePhi = Mathf.PI / 4f;
    public float waveC = 185f;

    [Header("Grass(변조) 파라미터")]
    public float grassBase = 180f;
    public float grassAMod = 20f;
    public float grassFMod = 0.1f;

    [System.NonSerialized]
    public List<float> diffs = new List<float>();
    [System.NonSerialized]
    public bool isValid = false;
    [System.NonSerialized]
    public List<float> recommended = new List<float>(); // 추천값 목록
}

#if UNITY_EDITOR
[CustomEditor(typeof(HapticPatternGraphChecker))]
public class HapticPatternGraphCheckerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var checker = (HapticPatternGraphChecker)target;
        if (checker.targetManager == null) return;

        var pattern = checker.targetManager.patterns.Find(p => p.tag == checker.patternTag);
        if (pattern == null)
        {
            EditorGUILayout.HelpBox("지정한 태그의 패턴이 BoxVibrationManager에 없습니다.", MessageType.Warning);
            return;
        }

        int n = pattern.levels.Length;
        checker.diffs.Clear();
        checker.isValid = true;
        checker.recommended.Clear();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("실측값 vs 추천 모델값(유효구간 포함)", EditorStyles.boldLabel);

        float lambda = checker.defaultLambda;
        float firstInput = pattern.levels.Length > 0 ? pattern.levels[0] : 200f; // 없으면 default

        for (int i = 0; i < n; i++)
        {
            float t = i * (pattern.stepDelay * 0.001f);
            float model = 0f;

            switch (checker.patternTag.ToLower())
            {
                case "stone":
                    model = firstInput * Mathf.Exp(-lambda * t);
                    break;
                case "wave":
                    model = checker.waveA * Mathf.Sin(2 * Mathf.PI * checker.waveF * t + checker.wavePhi) + checker.waveC;
                    break;
                case "grass":
                    model = checker.grassBase + checker.grassAMod * Mathf.Sin(2 * Mathf.PI * checker.grassFMod * t);
                    break;
                default:
                    model = pattern.levels[i];
                    break;
            }

            float rec = Mathf.Clamp(model, checker.validMin, checker.validMax);
            checker.recommended.Add(rec);

            float diff = Mathf.Abs(pattern.levels[i] - rec);

            bool inputValid = (pattern.levels[i] >= checker.validMin && pattern.levels[i] <= checker.validMax);
            bool modelValid = (rec >= checker.validMin && rec <= checker.validMax);

            string validityStr = "";
            if (!inputValid)
                validityStr += "[입력값 불감/과도]";
            if (!modelValid)
                validityStr += "[추천값 불감/과도]";

            EditorGUILayout.LabelField(
                $"Step {i}: 입력 {pattern.levels[i]}, 추천 {rec:F1}, diff {diff:F1} {validityStr}");

            if (diff > checker.tolerance || !inputValid || !modelValid)
                checker.isValid = false;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Step별 추천 모델값:", EditorStyles.boldLabel);
        string recArr = string.Join(", ", checker.recommended.ConvertAll(f => f.ToString("F0")));
        EditorGUILayout.LabelField(recArr);

        EditorGUILayout.Space();
        if (checker.isValid)
            EditorGUILayout.HelpBox("입력값이 추천 모델과 유효범위에 적합합니다! (적합)", MessageType.Info);
        else
            EditorGUILayout.HelpBox("경고: 일부 값이 추천/범위를 벗어남 (재설계 필요)", MessageType.Warning);
    }
}
#endif
