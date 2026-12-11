using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class ProceduralHapticCalculator : MonoBehaviour
{
    [Header("재질 테이블 (Size=4로 늘리고 채우기)")]
    public MaterialProperty[] materialProps;

    [System.Serializable]
    public class MaterialProperty
    {
        public string tag;
        public float density;      // kg/m³
        public float baseFreq;     // Hz
        [Range(0.01f, 0.1f)] public float k_A = 0.05f;
    }

    public int[] GenerateLevels(Collision collision, int toeIndex, float v_toe)
    {
        // 1️⃣ Vel_factor (collision.relativeVelocity 활용) [web:43]
        float vel_factor = collision.relativeVelocity.magnitude;
        if (v_toe > 0.5f) vel_factor *= 1.2f;  // Active 모드 강도 ↑

        // 2️⃣ A = k_A * S_toe * ρ * C_contact
        float S_toe = 4.5f - toeIndex * 0.25f;  // 네 순서: 새끼 작 → 엄지 큼
        var prop = materialProps?.FirstOrDefault(p => p.tag == collision.gameObject.tag);
        float rho = prop?.density ?? 1000f;
        float C_contact = collision.contacts.Length > 3 ? 0.4f : 0.9f;  // 면 vs 점
        float A = (prop?.k_A ?? 0.05f) * S_toe * rho * C_contact;

        // 3️⃣ o(n)
        float o_n = Mathf.Clamp01(collision.contacts.Length * 0.12f);

        // 4️⃣ sin + Impact
        float f = prop?.baseFreq ?? 80f;
        float impact_amp = 0.1f * collision.relativeVelocity.sqrMagnitude;

        // 5️⃣ levels 배열 생성 (20 steps)
        List<int> levels = new();
        for (float t = 0; t < 0.5f; t += 0.025f)
        {
            float sin_term = Mathf.Sin(2 * Mathf.PI * f * t);
            float impact = (t < 0.1f) ? impact_amp * Mathf.Exp(-t / 0.02f) : 0f;
            float intensity = vel_factor * A * o_n * sin_term + impact;
            levels.Add((int)Mathf.Clamp(intensity, 0, 255));
        }
        return levels.ToArray();
    }
}
