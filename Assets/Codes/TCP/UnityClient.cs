using System;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using System.Globalization;

public class UnityClient : MonoBehaviour
{
    private TcpClient client;
    private NetworkStream stream;
    private byte[] dataBuffer = new byte[1024];

    public string host = "127.0.0.1";
    public int port = 12345;

    public Transform ship;                 // arrastra tu nave aquí
    public float requestInterval = 0.05f;  // 20 Hz (ajusta)
    public float unityScale = 1.0f;         // escala si lo necesitas
    public float zPlane = 0f;              // plano Z donde se mueve

    private float requestTimer = 0f;
    private string rxAccum = "";           // para manejar mensajes por líneas

    void Start()
    {
        ConnectToServer();
    }

    void Update()
    {
        if (client == null || !client.Connected) return;

        // 1) Pedir dato cada cierto tiempo
        requestTimer += Time.deltaTime;
        if (requestTimer >= requestInterval)
        {
            requestTimer = 0f;
            SendMessageToServer("GET");
        }

        // 2) Leer respuesta(s)
        ReceiveData();
    }

    void ConnectToServer()
    {
        try
        {
            client = new TcpClient(host, port);
            stream = client.GetStream();
            Debug.Log("[UNITY] Connected to server.");
        }
        catch (Exception e)
        {
            Debug.LogError("[UNITY] Connect error: " + e.Message);
        }
    }

    void ReceiveData()
    {
        try
        {
            while (client.Available > 0)
            {
                int bytesRead = stream.Read(dataBuffer, 0, dataBuffer.Length);
                string chunk = Encoding.ASCII.GetString(dataBuffer, 0, bytesRead);

                rxAccum += chunk;

                // Procesar por líneas (porque Python manda \n)
                int newlineIndex;
                while ((newlineIndex = rxAccum.IndexOf('\n')) >= 0)
                {
                    string line = rxAccum.Substring(0, newlineIndex).Trim();
                    rxAccum = rxAccum.Substring(newlineIndex + 1);

                    if (!string.IsNullOrEmpty(line))
                        ProcessServerLine(line);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[UNITY] Receive error: " + e.Message);
        }
    }

    void ProcessServerLine(string line)
    {
        // Esperamos "x,y"
        // Usamos InvariantCulture por el punto decimal
        string[] parts = line.Split(',');
        if (parts.Length != 2) return;

        if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
            float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
        {
            Vector3 target = new Vector3(x * unityScale, y * unityScale, zPlane);
            if (ship != null) ship.position = target;
        }
    }

    void SendMessageToServer(string message)
    {
        if (client == null || !client.Connected) return;

        try
        {
            byte[] data = Encoding.ASCII.GetBytes(message + "\n");
            stream.Write(data, 0, data.Length);
        }
        catch (Exception e)
        {
            Debug.LogError("[UNITY] Send error: " + e.Message);
        }
    }

    void Disconnect()
    {
        try
        {
            if (stream != null) stream.Close();
            if (client != null) client.Close();
        }
        catch { }
        Debug.Log("[UNITY] Disconnected.");
    }

    void OnApplicationQuit()
    {
        SendMessageToServer("CLOSE");
        Disconnect();
    }
}
