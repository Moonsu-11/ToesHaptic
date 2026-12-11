//using UnityEngine;
//using System.Linq;

//public class ToeContactReporter : MonoBehaviour
//{
//    public OneShotHapticDispatcher dispatcher;

//    [Header("이 발가락 motor id (a~j)")]
//    public char toeMotorId = 'a';

//    [Header("인식 표면 태그")]
//    public string[] validSurfaceTags = { "Grass", "Stone", "Wave" };

//    [Header("Toe speed smoothing")]
//    [Range(0f, 1f)] public float toeVelocitySmoothing = 0.2f;

//    [Header("Use Rigidbody velocity for surface object")]
//    public bool useRigidbodyVelocityForSurface = true;

//    private Vector3 _lastPos;
//    private bool _init;
//    private float _vToe;

//    private void Awake()
//    {
//        if (dispatcher == null)
//            dispatcher = FindFirstObjectByType<OneShotHapticDispatcher>();
//    }

//    private void Update()
//    {
//        if (!_init)
//        {
//            _lastPos = transform.position;
//            _init = true;
//            return;
//        }

//        float dt = Time.deltaTime;
//        Vector3 d = transform.position - _lastPos;
//        float inst = (dt > 1e-6f) ? (d.magnitude / dt) : 0f;

//        _vToe = Mathf.Lerp(_vToe, inst, toeVelocitySmoothing);
//        _lastPos = transform.position;
//    }

//    private bool IsValidSurface(Collider other) => validSurfaceTags.Contains(other.tag);

//    private void OnTriggerEnter(Collider other)
//    {
//        if (!IsValidSurface(other)) return;
//        if (dispatcher == null) return;

//        // vObj
//        float vObj = 0f;
//        if (useRigidbodyVelocityForSurface)
//        {
//            Rigidbody rb = other.attachedRigidbody != null ? other.attachedRigidbody : other.GetComponentInParent<Rigidbody>();
//            if (rb != null) vObj = rb.velocity.magnitude;
//        }

//        // sharpness (SurfaceMeta 없으면 0.5 기본)
//        float sharp = 0.5f;
//        var meta = other.GetComponent<SurfaceMeta>();
//        if (meta != null) sharp = Mathf.Clamp01(meta.sharpness);

//        int n = 1; // 오늘은 1로 고정

//        dispatcher.RegisterEnter(other.tag, toeMotorId, _vToe, vObj, n, sharp);
//    }
//}


using UnityEngine;
using System.Linq;

public class ToeContactReporter : MonoBehaviour
{
    // [수정] 새로운 절차적 디스패처 참조
    public ProceduralHapticDispatcher dispatcher;

    [Header("이 발가락 motor id (a~j)")]
    public char toeMotorId = 'a';

    [Header("인식 표면 태그")]
    public string[] validSurfaceTags = { "Grass", "Stone", "Wave" };

    [Header("Toe speed smoothing")]
    [Range(0f, 1f)] public float toeVelocitySmoothing = 0.2f;

    [Header("Use Rigidbody velocity for surface object")]
    public bool useRigidbodyVelocityForSurface = true;

    private Vector3 _lastPos;
    private bool _init;
    private float _vToe;

    private void Awake()
    {
        // [수정] 씬에서 ProceduralHapticDispatcher를 찾습니다.
        if (dispatcher == null)
            dispatcher = Object.FindFirstObjectByType<ProceduralHapticDispatcher>();
    }

    private void Update()
    {
        if (!_init)
        {
            _lastPos = transform.position;
            _init = true;
            return;
        }

        float dt = Time.deltaTime;
        Vector3 d = transform.position - _lastPos;
        float inst = (dt > 1e-6f) ? (d.magnitude / dt) : 0f;

        // 속도 스무딩 (급격한 변화 방지)
        _vToe = Mathf.Lerp(_vToe, inst, toeVelocitySmoothing);
        _lastPos = transform.position;

        // 오른발 f~j의 기존 평활화 속력만 기록
        if (toeMotorId >= 'f' && toeMotorId <= 'j')
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            _speedLog.Append(Time.time.ToString("R", culture)).Append('\t');
            _speedLog.Append(Time.frameCount).Append('\t');
            _speedLog.Append(toeMotorId).Append('\t');
            _speedLog.Append(_vToe.ToString("R", culture))
         .Append("\tMOVE")
         .AppendLine();
        }
    }

    private bool IsValidSurface(Collider other) => validSurfaceTags.Contains(other.tag);

    private void OnTriggerEnter(Collider other)
    {
        if (!IsValidSurface(other)) return;
        if (dispatcher == null) return;

        // 객체 속도(vObj) 계산
        float vObj = 0f;
        if (useRigidbodyVelocityForSurface)
        {
            Rigidbody rb = other.attachedRigidbody != null ? other.attachedRigidbody : other.GetComponentInParent<Rigidbody>();
            if (rb != null) vObj = rb.velocity.magnitude;
        }

        // 표면 날카로움(sharpness) 메타데이터 확인
        float sharp = 0.5f;
        var meta = other.GetComponent<SurfaceMeta>();
        if (meta != null) sharp = Mathf.Clamp01(meta.sharpness);

        int n = 1; // 기본 접촉점 수

        // 실제 접촉 시작 시각과 그때의 속력을 기록
        if (toeMotorId >= 'f' && toeMotorId <= 'j')
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            _speedLog.Append(Time.time.ToString("R", culture)).Append('\t');
            _speedLog.Append(Time.frameCount).Append('\t');
            _speedLog.Append(toeMotorId).Append('\t');
            _speedLog.Append(_vToe.ToString("R", culture))
                     .Append("\tCONTACT_ENTER")
                     .AppendLine();
        }

        // [핵심] 절차적 모델 엔진으로 물리 파라미터 전달
        dispatcher.RegisterEnter(other.tag, toeMotorId, _vToe, vObj, n, sharp);

        Debug.Log($"[Haptic Event] Toe:{toeMotorId} -> Surface:{other.tag} (vToe:{_vToe:F2}, vObj:{vObj:F2})");
    }

    // 속력 로그 저장용
    private readonly System.Text.StringBuilder _speedLog =
        new System.Text.StringBuilder(
            "time_s\tframe\ttoe_id\tspeed_mps\tevent\n");

    private bool _speedLogSaved = false;



    private void SaveSpeedLog()
    {
        if (_speedLogSaved) return;
        if (toeMotorId < 'f' || toeMotorId > 'j') return;

        try
        {
            string fileName =
                "ToeSpeed_" + toeMotorId + "_" +
                System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                ".txt";

            string path = System.IO.Path.Combine(
                Application.persistentDataPath,
                fileName);

            System.IO.File.WriteAllText(path, _speedLog.ToString());

            _speedLogSaved = true;
            Debug.Log("[속력 TXT 저장] " + path);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[속력 저장 실패] " + ex.Message);
        }
    }

    private void OnApplicationQuit()
    {
        SaveSpeedLog();
    }

    private void OnDisable()
    {
        SaveSpeedLog();
    }


}