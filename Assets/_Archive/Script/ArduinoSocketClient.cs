//using UnityEngine;
//using System.Net.Sockets;
//using System.Text;

//public class ArduinoSocketClient : MonoBehaviour
//{
//    TcpClient client;
//    NetworkStream stream;
//    public string serverIP = "127.0.0.1";
//    public int serverPort = 65432;

//    void Start()
//    {
//        try
//        {
//            client = new TcpClient(serverIP, serverPort);
//            stream = client.GetStream();
//            Debug.Log("Connected to Python server");
//        }
//        catch (System.Exception e)
//        {
//            Debug.LogError("Connection failed: " + e.Message);
//        }
//    }

//    // 콤마(,)로 구분된 여러 알파벳 문자열 전송
//    public void SendCommands(string motorChars)
//    {
//        if (stream != null && stream.CanWrite)
//        {
//            byte[] data = Encoding.ASCII.GetBytes(motorChars + "\n"); // \n 끝으로 구분
//            stream.Write(data, 0, data.Length);
//            Debug.Log($"Sent to server: {motorChars}");
//        }
//    }

//    private void OnApplicationQuit()
//    {
//        if (stream != null)
//            stream.Close();
//        if (client != null)
//            client.Close();
//    }
//}

using UnityEngine;
using System.Net.Sockets;
using System.Text;

public class ArduinoSocketClient : MonoBehaviour
{
    TcpClient client;
    NetworkStream stream;
    public string serverIP = "127.0.0.1";
    public int serverPort = 65432;

    void Start()
    {
        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            Debug.Log("Connected to Python server");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Connection failed: " + e.Message);
        }
    }

    // 콤마(,)로 구분된 문자열 전송
    public void SendCommands(string motorChars)
    {
        if (stream != null && stream.CanWrite)
        {
            byte[] data = Encoding.ASCII.GetBytes(motorChars + "\n"); // \n 끝으로 구분
            stream.Write(data, 0, data.Length);
            Debug.Log($"Sent to server: {motorChars}");
        }
    }

    private void OnApplicationQuit()
    {
        if (stream != null)
            stream.Close();
        if (client != null)
            client.Close();
    }
}
