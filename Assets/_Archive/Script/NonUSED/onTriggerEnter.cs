using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandCollision : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            Debug.Log("손이 공에 닿았음!");

            Rigidbody ballRb = other.GetComponent<Rigidbody>();
            if (ballRb != null)
            {
                Vector3 pushDir = (other.transform.position - transform.position).normalized;
                ballRb.AddForce(pushDir * 5f, ForceMode.Impulse);
            }
        }
    }
}