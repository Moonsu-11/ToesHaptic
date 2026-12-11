using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class WaveController : MonoBehaviour
{
    public float amplitude = 0.2f;  // 파도 높이 크기
    public float frequency = 2f;    // 파도 주기 조절
    public float speed = 1f;        // 파도 이동 속도

    Mesh mesh;
    Vector3[] originalVertices;
    Vector3[] vertices;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        originalVertices = mesh.vertices;
    }

    void Update()
    {
        vertices = new Vector3[originalVertices.Length];
        float time = Time.time;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertex = originalVertices[i];
            vertex.y = amplitude * Mathf.Sin(frequency * vertex.x + speed * time);
            vertices[i] = vertex;
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
    }
}
