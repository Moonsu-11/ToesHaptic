//using UnityEngine;

//public class GridSpawner : MonoBehaviour
//{
//    public GameObject emptyPrefab; // 빈 오브젝트 프리팹
//    public int rowCount = 50;
//    public int colCount = 50;
//    public float xSpacing = 0.05f;
//    public float ySpacing = 0.05f;

//    void Start()
//    {
//        for (int x = 0; x < rowCount; x++)
//        {
//            for (int y = 0; y < colCount; y++)
//            {
//                Vector3 position = new Vector3(x * xSpacing, 0, y * ySpacing);
//                GameObject obj = Instantiate(emptyPrefab, position, Quaternion.identity, this.transform);
//                obj.name = $"Empty_{x}_{y}";
//            }
//        }
//    }
//}


using UnityEngine;

public class GridSpawner : MonoBehaviour
{
    public GameObject emptyPrefab; // 빈 오브젝트 프리팹
    public int rowCount = 100;
    public int colCount = 500;
    public float xSpacing = 1f;
    public float ySpacing = 1f;

    void Start()
    {
        Vector3 basePos = transform.position;  // 스크립트가 부착된 오브젝트 위치 기준

        for (int x = 0; x < rowCount; x++)
        {
            for (int y = 0; y < colCount; y++)
            {
                Vector3 position = basePos + new Vector3(x * xSpacing, 0, y * ySpacing);
                GameObject obj = Instantiate(emptyPrefab, position, Quaternion.identity, this.transform);
                obj.name = $"Empty_{x}_{y}";
            }
        }
    }
}
