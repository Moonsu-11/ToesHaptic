using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class ProceduralHapticDispatcher : MonoBehaviour
{
    public enum ConditionMode
    {
        Base = 0,
        
        [InspectorName("Speed/Impact")]
        C1_SpeedOnly = 1,
        [InspectorName("Material")]
        C2_MaterialOnly = 2,
        [InspectorName("ToesHaptic")]
        Ours_Full = 4
    }

    [Header("Condition")]
    public ConditionMode mode = ConditionMode.Ours_Full;

    [Header("Batched Sender")]
    public BatchedBluetoothHapticManager batched;
    public int delayMs = 25;
    [Range(2, 20)] public int maxSteps = 8;
    [Range(1, 10)] public int maxMotorsPerHit = 10;

    [Header("Global Gain")]
    [Range(0.5f, 1.5f)] public float kA = 0.8f;
    public float vThreshold = 0.5f;

    [Header("Toe Area Scale")]
    public float bigToeScale = 1.0f;
    public float secondThirdScale = 0.85f;
    public float fourthScale = 0.75f;
    public float littleScale = 0.65f;

    [Header("Material Weight")]
    public float stoneWeight = 1.0f;
    public float waveWeight = 0.7f;
    public float grassWeight = 0.3f;

    [Header("Contact Scale")]
    public float pointScale = 1.0f;
    public float areaScale = 1.5f;
    public float vRef = 1.0f;
    public int nMax = 3;
    public float w_v = 0.4f;
    public float w_n = 0.4f;
    public float w_s = 0.2f;

    [Header("Texture Gain")]
    public float stoneTextureGain = 1.0f;
    public float grassTextureGain = 0.7f;
    public float waveTextureGain = 0.5f;

    [Header("Impact")]
    public float impactSpeedThreshold = 0.3f;
    public float waveImpactBeta = 0.8f;
    public float waveImpactLambda = 0.05f;

    [Header("Base Constant Level")]
    [Range(0f, 1f)] public float baseConstantLevel = 0.4f;

    [Header("Noise LPF")]
    [Range(0f, 1f)] public float noiseLPF = 0.6f;

    private readonly Dictionary<char, float> _noiseState = new();

    [Header("Logger")]
    public HapticDataLogger hapticLogger;

    private struct ContactEvt
    {
        public string tag;
        public char toeId;
        public float vToe;
        public float vObj;
        public int n;
        public float sharp;
    }

    private readonly List<ContactEvt> _contacts = new();
    private int _collectFrame = -1;
    private const float CommonDecaySeconds = 0.12f;

    
    private void OnValidate()
    {
        ApplyPaperParameters();
        MigrateCondition();
    }

    private void Awake()
    {
        ApplyPaperParameters();
        MigrateCondition();
    }

    [ContextMenu("Apply Paper Parameters")]
    public void ApplyPaperParameters()
    {
        delayMs = 25;
        maxSteps = 8;
        
        maxMotorsPerHit = 10;
        kA = 0.8f;
        vThreshold = 0.5f;
        bigToeScale = 1.0f;
        secondThirdScale = 0.85f;
        fourthScale = 0.75f;
        littleScale = 0.65f;
        stoneWeight = 1.0f;
        waveWeight = 0.7f;
        grassWeight = 0.3f;
        pointScale = 1.0f;
        areaScale = 1.5f;
        vRef = 1.0f;
        nMax = 3;
        w_v = 0.4f;
        w_n = 0.4f;
        w_s = 0.2f;
        stoneTextureGain = 1.0f;
        grassTextureGain = 0.7f;
        waveTextureGain = 0.5f;
        impactSpeedThreshold = 0.3f;
        waveImpactBeta = 0.8f;
        waveImpactLambda = 0.05f;
        baseConstantLevel = 0.4f;
        noiseLPF = 0.6f;
    }

    private void MigrateCondition()
    {
        
        if ((int)mode == 3)
            mode = ConditionMode.C1_SpeedOnly;
    }

    private void OnDisable()
    {
        _contacts.Clear();
        _collectFrame = -1;
    }

    private static bool IsSurface(string tag, string expected)
    {
        return string.Equals(tag, expected, System.StringComparison.OrdinalIgnoreCase);
    }

    private static float GetPaperSharpness(string tag, float fallback)
    {
        if (IsSurface(tag, "Grass")) return 0.3f;
        if (IsSurface(tag, "Stone") || IsSurface(tag, "Wave")) return 0.5f;
        return Mathf.Clamp01(fallback);
    }

    public void RegisterEnter(string surfaceTag, char toeId, float vToe, float vObj, int n, float sharpness01)
    {
        if (!isActiveAndEnabled) return;
        toeId = char.ToLowerInvariant(toeId);
        if (toeId < 'a' || toeId > 'j') return;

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
            sharp = GetPaperSharpness(surfaceTag, sharpness01)
        });
    }

    private void LateUpdate()
    {
        if (_contacts.Count == 0) return;
        
        if (batched == null)
        {
            _contacts.Clear();
            return;
        }
        ApplyPaperParameters();
        MigrateCondition();

        var motors = _contacts.Select(c => c.toeId)
                              .Distinct()
                              .Take(maxMotorsPerHit)
                              .ToList();

        batched.stepDelayMs = delayMs;

        foreach (var toe in motors)
        {
            var c = _contacts.First(x => x.toeId == toe);

            int[] seq = GeneratePattern(c);

            if (hapticLogger != null)
            {
                
                hapticLogger.LogHapticEvent(toe, mode.ToString(), seq);
            }

            batched.QueueMotorSequence(toe, seq);
        }

        batched.FlushNow();
        _contacts.Clear();
    }

    private int[] GeneratePattern(ContactEvt c)
    {
        int[] seq = new int[maxSteps];

        for (int i = 0; i < maxSteps; i++)
        {
            float t = (i * delayMs) / 1000f;
            int level = ComputeLevel(c, t);

            float env = Mathf.Exp(-t / CommonDecaySeconds);
            seq[i] = Mathf.Clamp(Mathf.RoundToInt(level * env), 0, 255);
        }

        return seq;
    }

    private int ComputeLevel(ContactEvt c, float tLocal)
    {
        float vRel = Mathf.Abs(c.vToe - c.vObj);
        float deltaObj = GetDeltaObj(c.tag);
        float alpha_m = GetTextureGain(c.tag);

        float G = 1f;
        float tex = 0f;
        float impact = 0f;

        switch (mode)
        {
            case ConditionMode.Base:
                G = 1f;
                tex = baseConstantLevel;
                break;

            case ConditionMode.C1_SpeedOnly:
                G = ComputeGlobalScale(c, 1f);
                tex = baseConstantLevel;
                impact = ComputeImpact(c.tag, vRel, tLocal);
                break;

            case ConditionMode.C2_MaterialOnly:
                G = 1f;
                tex = NextTextureSample(c.toeId) * alpha_m * deltaObj;
                break;

            case ConditionMode.Ours_Full:
                G = ComputeGlobalScale(c, deltaObj);
                tex = NextTextureSample(c.toeId) * alpha_m;
                impact = ComputeImpact(c.tag, vRel, tLocal);
                break;

            default:
                throw new System.InvalidOperationException("Invalid haptic condition: " + (int)mode);
        }

        float H = G * tex + impact;

        float norm = Mathf.Clamp(H, -1f, 1f) * 0.5f + 0.5f;
        return Mathf.RoundToInt(norm * 255f);
    }

    private float ComputeGlobalScale(ContactEvt c, float deltaObj)
    {
        float vRel = Mathf.Abs(c.vToe - c.vObj);
        float vMag = Mathf.Abs(c.vToe);
        float Vfactor = (vMag >= vThreshold) ? vRel : Mathf.Abs(c.vObj);

        float S_toe = GetToeScale(c.toeId);
        float Ccontact = ComputeContactScale(vRel, c.n, c.sharp);

        return Mathf.Clamp(Vfactor * kA * S_toe * deltaObj * Ccontact, 0f, 2f);
    }

    private float ComputeImpact(string tag, float vRel, float tLocal)
    {
        if (!IsSurface(tag, "Wave")) return 0f;
        if (vRel < impactSpeedThreshold) return 0f;

        float A = waveImpactBeta * Mathf.Clamp(vRel, 0f, 3f);
        return Mathf.Clamp(A * Mathf.Exp(-tLocal / waveImpactLambda), 0f, 1f);
    }

    private float NextTextureSample(char toeId)
    {
        float w = Random.Range(-1f, 1f);
        _noiseState.TryGetValue(toeId, out float prev);
        float next = prev * noiseLPF + w * (1f - noiseLPF);
        _noiseState[toeId] = next;
        return next;
    }

    private float ComputeContactScale(float vRel, int n, float sharp)
    {
        float vHat = Mathf.Min(vRel / vRef, 1f);
        float nHat = Mathf.Min((float)n / nMax, 1f);

        float alpha = Mathf.Clamp01(w_v * vHat + w_n * nHat - w_s * sharp);
        return (1f - alpha) * pointScale + alpha * areaScale;
    }

    private float GetDeltaObj(string tag) =>
        IsSurface(tag, "Stone") ? stoneWeight :
        IsSurface(tag, "Wave") ? waveWeight :
        IsSurface(tag, "Grass") ? grassWeight : 1f;

    private float GetTextureGain(string tag) =>
        IsSurface(tag, "Stone") ? stoneTextureGain :
        IsSurface(tag, "Wave") ? waveTextureGain :
        IsSurface(tag, "Grass") ? grassTextureGain : 1f;

    private float GetToeScale(char toeId)
    {
        toeId = char.ToLowerInvariant(toeId);

        return toeId switch
        {
            // Big toe: left e, right f
            'e' or 'f' => bigToeScale,

            // Second and third toes: left d/c, right g/h
            'd' or 'c' or 'g' or 'h' => secondThirdScale,

            // Fourth toe: left b, right i
            'b' or 'i' => fourthScale,

            // Little toe: left a, right j
            'a' or 'j' => littleScale,

            _ => 1f
        };
    }
}