using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class WaveDeformer : MonoBehaviour
{
    public float amplitude = 0.5f;   // 파도가 변형하는 최대 높이
    public float frequency = 1f;     // 파도의 간격 조절
    public float speed = 1f;         // 파도 이동속도

    private Mesh mesh;
    private Vector3[] originalVertices;
    private Vector3[] displacedVertices;

    void Start()
    {
        // 메시와 원래 정점들을 가져옴
        mesh = GetComponent<MeshFilter>().mesh;
        originalVertices = mesh.vertices;
        displacedVertices = new Vector3[originalVertices.Length];
    }

    void Update()
    {
        float time = Time.time;

        for (int i = 0; i < originalVertices.Length; i++)
        {
            Vector3 vertex = originalVertices[i];

            // x 위치를 기준으로 z 위치를 사인 함수로 변형 (경계선이 파도처럼 움직임)
            vertex.z = amplitude * Mathf.Sin(frequency * vertex.x + speed * time);

            // 필요하다면 y축 변형도 추가 가능 (위아래 움직임)
            // vertex.y = amplitude * Mathf.Sin(frequency * vertex.x + speed * time);

            displacedVertices[i] = vertex;
        }

        // 변경된 정점들로 메시 업데이트
        mesh.vertices = displacedVertices;
        mesh.RecalculateNormals();
    }
}
