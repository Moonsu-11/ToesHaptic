using UnityEngine;

public class ToesCollisionLogger : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        // 충돌한 상대방 오브젝트가 Water 태그를 가지고 있고
        // 충돌 콜라이더가 MeshCollider인지 확인
        if (collision.gameObject.CompareTag("Water"))
        {
            Collider otherCollider = collision.collider;
            if (otherCollider is MeshCollider)
            {
                Debug.Log(gameObject.name + " : Water와 접촉");
            }
        }
    }
}
