using UnityEngine;

public class WaveOscillator : MonoBehaviour
{
    public float minY = -9f;
    public float maxY = -8.5f;
    public float speed = 1f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        float range = (maxY - minY) / 2f;
        float midY = (maxY + minY) / 2f;
        float sinValue = Mathf.Sin(Time.time * speed);
        float newY = midY + sinValue * range;
        transform.position = new Vector3(startPos.x, newY, startPos.z);
    }

    // ÇÝÆ½¿ë ¿ÀÇÁ¼Â °ø°³
    public float GetWaveOffset()
    {
        float sinValue = Mathf.Sin(Time.time * speed);
        return sinValue * ((maxY - minY) / 2f);
    }
}
