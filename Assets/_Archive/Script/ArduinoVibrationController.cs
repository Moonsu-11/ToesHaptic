using UnityEngine;
using System.IO.Ports;

public class ArduinoVibrationController : MonoBehaviour
{
    SerialPort serialPort;
    public string portName = "COM3";  // 연결된 아두이노 포트명 설정
    public int baudRate = 9600;
    public char vibChar = '3';        // 이 오브젝트가 보낼 문자 세팅

    void Start()
    {
        try
        {
            serialPort = new SerialPort(portName, baudRate);
            serialPort.Open();
            serialPort.ReadTimeout = 100;
            Debug.Log("Serial port opened: " + portName);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to open serial port: " + e.Message);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (serialPort != null && serialPort.IsOpen)
        {
            try
            {
                serialPort.Write(vibChar.ToString());
                Debug.Log("Sent to Arduino: " + vibChar);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Failed to write to serial port: " + e.Message);
            }
        }
    }

    void OnApplicationQuit()
    {
        if (serialPort != null && serialPort.IsOpen)
        {
            serialPort.Close();
            Debug.Log("Serial port closed");
        }
    }
}
