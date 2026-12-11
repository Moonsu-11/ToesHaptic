using UnityEngine;
using ArduinoBluetoothAPI;

public class HapticTrigger : MonoBehaviour
{
    BluetoothHelper bluetoothHelper;

    void Start()
    {
        bluetoothHelper = BluetoothHelper.GetInstance("HC-05"); // HC-06 블루투스 명칭
        bluetoothHelper.OnConnected += OnConnected;
        bluetoothHelper.OnConnectionFailed += OnConnectionFailed;
        bluetoothHelper.Connect();
    }

    void OnConnected(BluetoothHelper helper)
    {
        // 스트림 방식은 반드시 명시적으로 지정 (줄바꿈 문자 '\n' 기준)
        helper.setTerminatorBasedStream("\n");
        helper.StartListening();
        Debug.Log("Bluetooth connected and listening started.");
    }

    void OnConnectionFailed(BluetoothHelper helper)
    {
        Debug.LogError("Bluetooth connection failed.");
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Toes") && this.CompareTag("Object"))
        {
            if (bluetoothHelper != null && bluetoothHelper.isConnected())
            {
                bluetoothHelper.SendData("1\n"); // 반드시 '\n'을 붙여서 전송
                Debug.Log("Sent vibrate signal via Bluetooth.");
            }
        }
    }

    void OnDestroy()
    {
        if (bluetoothHelper != null)
        {
            bluetoothHelper.Disconnect();
            Debug.Log("Bluetooth disconnected.");
        }
    }
}
