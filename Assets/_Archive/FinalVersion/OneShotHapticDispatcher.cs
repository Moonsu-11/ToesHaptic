using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class OneShotHapticDispatcher : MonoBehaviour
{
    public enum ConditionMode { A_File, B_Fixed, C_Procedural }

    [Header("Mode")]
    public ConditionMode mode = ConditionMode.A_File;

    [Header("Batched")]
    public BatchedBluetoothHapticManager batched;
    public int delayMs = 25;

    [Header("Safety (9600)")]
    [Range(2, 20)] public int maxSteps = 8;          // ✅ 9600 안정 우선
    [Range(1, 10)] public int maxMotorsPerHit = 4;   // ✅ 한 번에 너무 많이 보내면 길어짐

    // ===== A: 파일 기반 =====
    [Header("A: File Patterns (surfaceTag -> levels)")]
    public TextAsset[] arduinoReadyFiles; // 파일명 = tag (Stone/Grass/Wave)

    // ===== B: 고정 패턴 =====
    [System.Serializable]
    public class FixedPattern
    {
        public string surfaceTag;
        public int[] levels;
        public int intervalMs = 25;
    }
    [Header("B: Fixed Patterns")]
    public List<FixedPattern> fixedPatterns = new();

    // ===== C: 물리 모델 파라미터 =====
    [Header("C: Physics Model Params")]
    [Range(0.5f, 1.5f)] public float kA = 0.8f;
    public float vThreshold = 0.5f;

    [Header("Toe area scale")]
    public float bigToeScale = 1.0f;
    public float secondThirdScale = 0.85f;
    public float fourthScale = 0.75f;
    public float littleScale = 0.65f;

    [Header("Material weight Δ_obj")]
    public float stoneWeight = 1.0f;
    public float waveWeight = 0.7f;
    public float grassWeight = 0.3f;

    [Header("Multi-contact")]
    public float singleContactScale = 0.8f;
    public float multiContactScale = 0.9f;

    [Header("Contact scale")]
    public float pointScale = 1.0f;
    public float areaScale = 1.5f;
    public float vRef = 1.0f;
    public int nMax = 3;
    public float sharpSoft = 0.3f;
    public float sharpNormal = 0.5f;
    public float sharpSharp = 0.8f;
    public float w_v = 0.3f;
    public float w_n = 0.3f;
    public float w_s = 0.2f;

    [Header("Texture gain α_m")]
    public float stoneTextureGain = 1.0f;
    public float grassTextureGain = 0.7f;
    public float waveTextureGain = 0.5f;

    [Header("Impact (Wave)")]
    public float impactSpeedThreshold = 0.6f;
    public float waveImpactBeta = 0.8f;
    public float waveImpactLambda = 0.05f; // sec

    [Header("Noise LPF")]
    [Range(0f, 1f)] public float noiseLPF = 0.6f;

    // per-toe noise state (one-shot에서도 연속감 주기)
    private readonly Dictionary<char, float> _noiseState = new();

    // file cache
    private readonly Dictionary<string, int[]> _filePatternByTag = new();

    private struct ContactEvt
    {
        public string tag;
        public char toeId;
        public float vToe;     // Enter 순간 toe speed
        public float vObj;     // Enter 순간 object speed
        public int n;          // multi-contact (오늘은 1)
        public float sharp;    // meta.sharpness (없으면 기본)
    }

    private readonly List<ContactEvt> _contacts = new();
    private int _collectFrame = -1;

    private void Awake()
    {
        if (batched == null) batched = GetComponent<BatchedBluetoothHapticManager>();
        LoadFiles();
    }

    private void LoadFiles()
    {
        _filePatternByTag.Clear();
        if (arduinoReadyFiles == null) return;

        foreach (var f in arduinoReadyFiles)
        {
            if (f == null) continue;
            string tag = f.name;

            string raw = f.text.Replace("\r", "").Trim();
            var parts = raw.Split('|');
            if (parts.Length < 2) continue;

            string levelsStr = parts[0].Trim();
            string delayStr = parts[1].Trim();

            if (int.TryParse(delayStr, out int d))
                delayMs = Mathf.Max(1, d);

            var toks = levelsStr.Split(',');
            List<int> lv = new();
            foreach (var t in toks)
            {
                if (int.TryParse(t.Trim(), out int v))
                    lv.Add(Mathf.Clamp(v, 0, 255));
            }

            if (lv.Count == 0) continue;

            int[] arr = lv.Take(maxSteps).ToArray();
            _filePatternByTag[tag] = arr;

            Debug.Log($"[A] Loaded tag={tag} steps={arr.Length} delay={delayMs}");
        }
    }

    // ✅ ToeContactReporter가 Enter 때 호출 (속도/샤프니스 포함 버전)
    public void RegisterEnter(string surfaceTag, char toeId, float vToe, float vObj, int n, float sharpness01)
    {
        if (_collectFrame != Time.frameCount)
        {
            _collectFrame = Time.frameCount;
            _contacts.Clear();
        }

        _contacts.Add(new ContactEvt
        {
            tag = surfaceTag,
            toeId = toeId,
            vToe = vToe,
            vObj = vObj,
            n = Mathf.Max(1, n),
            sharp = Mathf.Clamp01(sharpness01)
        });
    }

    private void LateUpdate()
    {
        if (_contacts.Count == 0) return;
        if (batched == null) { _contacts.Clear(); return; }

        // ✅ 같은 프레임에 여러 tag 섞이면 첫 tag 기준(현실적으로 거의 없음)
        string tag = _contacts[0].tag;

        // ✅ motor 수 제한 + 중복 제거
        var motors = _contacts.Select(c => c.toeId).Distinct().Take(maxMotorsPerHit).ToList();

        if (mode == ConditionMode.A_File)
        {
            if (_filePatternByTag.TryGetValue(tag, out int[] levels))
            {
                batched.stepDelayMs = delayMs;
                batched.QueueSameSequenceForMotors(motors, levels);
                batched.FlushNow();
            }
            else Debug.LogWarning($"[A] No file pattern for tag={tag}");
        }
        else if (mode == ConditionMode.B_Fixed)
        {
            var p = fixedPatterns.FirstOrDefault(x => x.surfaceTag == tag);
            if (p != null && p.levels != null && p.levels.Length > 0)
            {
                batched.stepDelayMs = Mathf.Max(1, p.intervalMs);
                int[] lv = p.levels.Take(maxSteps).ToArray();
                batched.QueueSameSequenceForMotors(motors, lv);
                batched.FlushNow();
            }
            else Debug.LogWarning($"[B] No fixed pattern for tag={tag}");
        }
        else // ✅ C_Procedural (Physics model one-shot)
        {
            batched.stepDelayMs = delayMs;

            // toe별 패턴 생성해서 한 줄로 묶기
            foreach (var toe in motors)
            {
                // 해당 toe의 contact evt 하나 찾기 (동일 프레임에 중복 들어오면 첫 번째 사용)
                var c = _contacts.First(x => x.toeId == toe);

                int[] seq = GeneratePhysicsPattern(
                    surfaceTag: c.tag,
                    toeId: c.toeId,
                    vToe: c.vToe,
                    vObj: c.vObj,
                    n: c.n,
                    sharpness01: c.sharp,
                    steps: maxSteps,
                    stepDelayMs: delayMs
                );

                batched.QueueMotorSequence(toe, seq);
            }

            batched.FlushNow();
        }

        _contacts.Clear();
    }

    // =========================
    // C: Physics pattern generator (Enter 1회)
    // =========================
    private int[] GeneratePhysicsPattern(string surfaceTag, char toeId, float vToe, float vObj, int n, float sharpness01, int steps, int stepDelayMs)
    {
        steps = Mathf.Clamp(steps, 2, 20);
        int[] seq = new int[steps];

        for (int i = 0; i < steps; i++)
        {
            float t = (i * stepDelayMs) / 1000f; // sec
            int level = ComputeInstantLevel(surfaceTag, toeId, vToe, vObj, n, sharpness01, t);

            // 한 번 울림 느낌: 감쇠 envelope (너무 싫으면 아래 env=1로 바꿔)
            float env = Mathf.Exp(-t / 0.12f);
            seq[i] = Mathf.Clamp(Mathf.RoundToInt(level * env), 0, 255);
        }

        return seq;
    }

    private int ComputeInstantLevel(string surfaceTag, char toeId, float vToe, float vObj, int n, float sharpness01, float tLocal)
    {
        float deltaObj = GetDeltaObj(surfaceTag);
        float alpha_m = GetTextureGain(surfaceTag);
        float sharpness = GetSharpness(surfaceTag, sharpness01);

        float G = ComputeGlobalScale(vToe, vObj, toeId, n, deltaObj, sharpness);

        float tex = NextTextureSample(toeId) * alpha_m;

        float vRel = Mathf.Abs(vToe - vObj);
        float impact = NextImpactSample_OneShot(surfaceTag, vRel, tLocal);

        float H = G * tex + impact;

        float Hclamp = Mathf.Clamp(H, -1.0f, 1.0f);
        float norm01 = Hclamp * 0.5f + 0.5f;
        int level = Mathf.Clamp(Mathf.RoundToInt(norm01 * 255f), 0, 255);
        return level;
    }

    private float NextTextureSample(char toeId)
    {
        float w = Random.Range(-1f, 1f);
        _noiseState.TryGetValue(toeId, out float prev);
        float next = prev * noiseLPF + w * (1f - noiseLPF);
        _noiseState[toeId] = next;
        return next;
    }

    private float NextImpactSample_OneShot(string surfaceTag, float vRel, float tLocal)
    {
        if (surfaceTag != "Wave") return 0f;
        if (vRel < impactSpeedThreshold) return 0f;

        float A = waveImpactBeta * Mathf.Clamp(vRel, 0f, 3f);
        float val = A * Mathf.Exp(-tLocal / Mathf.Max(1e-4f, waveImpactLambda));
        return Mathf.Clamp(val, 0f, 1.0f);
    }

    // ===== helpers =====
    private float GetDeltaObj(string surfaceTag) => surfaceTag switch
    {
        "Stone" => stoneWeight,
        "Wave" => waveWeight,
        "Grass" => grassWeight,
        _ => 1.0f
    };

    private float GetTextureGain(string surfaceTag) => surfaceTag switch
    {
        "Stone" => stoneTextureGain,
        "Wave" => waveTextureGain,
        "Grass" => grassTextureGain,
        _ => 1.0f
    };

    private float GetSharpness(string surfaceTag, float sharpness01)
    {
        // SurfaceMeta가 없으면 tag 기본값, 있으면 전달값 사용
        if (sharpness01 >= 0f) return Mathf.Clamp01(sharpness01);

        return surfaceTag switch
        {
            "Stone" => sharpSharp,
            "Grass" => sharpSoft,
            "Wave" => sharpNormal,
            _ => sharpNormal
        };
    }

    private float GetToeAreaScale(char toeId)
    {
        int idx = toeId - 'a';
        return idx switch
        {
            0 => bigToeScale,
            1 or 2 => secondThirdScale,
            3 => fourthScale,
            _ => littleScale
        };
    }

    private float ComputeGlobalScale(float vToe, float vObj, char toeId, int n, float deltaObj, float sharpness)
    {
        float vRel = Mathf.Abs(vToe - vObj);
        float vMag = Mathf.Abs(vToe);
        float Vfactor = (vMag >= vThreshold) ? vRel : Mathf.Abs(vObj);

        float S_toe = GetToeAreaScale(toeId);
        float Cmulti = (n <= 1) ? singleContactScale : multiContactScale;
        float Ccontact = ComputeContactScale(vRel, n, sharpness);

        float G = Vfactor * kA * S_toe * deltaObj * Cmulti * Ccontact;
        return Mathf.Clamp(G, 0f, 2.0f);
    }

    private float ComputeContactScale(float vRel, int n, float sharpness)
    {
        float vHat = Mathf.Min(vRel / Mathf.Max(1e-4f, vRef), 1f);
        float nHat = Mathf.Min((float)n / Mathf.Max(1, nMax), 1f);

        float alpha = w_v * vHat + w_n * nHat - w_s * sharpness;
        alpha = Mathf.Clamp01(alpha);

        float C = (1f - alpha) * pointScale + alpha * areaScale;
        return C;
    }
}
