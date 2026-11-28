using Mirror;
using UnityEngine;

// Панель подключения: хост, клиент, сервер. Висит на объекте GameHub.
public class NetUI : MonoBehaviour
{
    public string address = "localhost";
    public ushort port = 7777;

    NetworkManager nm;
    string status = "";
    bool lastConnected;
    bool lastRunning;

    void Start()
    {
        nm = NetworkManager.singleton;
        if (nm == null)
        {
            Debug.LogError("[NetUI] NetworkManager не найден в сцене");
            return;
        }
        nm.networkAddress = address;

        AutoStartFromCommandLine();
    }

    // Запуск без ручного клика: CrimeBay.exe -host  |  CrimeBay.exe -client 192.168.0.2
    void AutoStartFromCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();

            if (a == "-host" || a == "--host")
            {
                Debug.Log("[NetUI] авто-хост");
                nm.networkAddress = "localhost";
                address = "localhost";
                nm.StartHost();
                return;
            }

            if ((a == "-client" || a == "--client") && i + 1 < args.Length)
            {
                string target = args[i + 1];
                Debug.Log("[NetUI] авто-клиент: " + target);
                nm.networkAddress = target;
                address = target;
                nm.StartClient();
                return;
            }
        }
    }

    void Update()
    {
        bool running = NetworkServer.active || NetworkClient.active;
        bool connected = NetworkClient.isConnected;

        if (connected != lastConnected)
        {
            lastConnected = connected;
            Debug.Log("[NetUI] " + (connected ? "клиент подключён" : "клиент отключён"));
        }

        if (running != lastRunning)
        {
            lastRunning = running;
            Debug.Log("[NetUI] сеть " + (running ? "запущена" : "остановлена") +
                      " server=" + NetworkServer.active + " client=" + NetworkClient.active);
        }

        if (NetworkServer.active && NetworkClient.isConnected)
            status = "Хост: " + NetworkServer.connections.Count + " игр.";
        else if (NetworkClient.isConnected)
            status = "Клиент подключён";
        else if (NetworkServer.active)
            status = "Сервер: " + NetworkServer.connections.Count + " игр.";
    }

    void OnGUI()
    {
        if (nm == null) return;

        bool running = NetworkServer.active || NetworkClient.active;
        if (running) return;

        float w = 360f;
        float x = 20f;
        float y = 20f;

        GUI.Box(new Rect(x, y, w, 226f), GUIContent.none, UiSkin.Panel);

        GUI.color = Palette.Alpha(Palette.HudAccent, 0.95f);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, w - 2f, 3f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(x + 16f, y + 12f, w - 32f, 30f), "CRIME BAY", UiSkin.Header);
        GUI.Label(new Rect(x + 16f, y + 46f, w - 32f, 20f), "адрес (для клиента):", UiSkin.Small);

        address = GUI.TextField(new Rect(x + 16f, y + 66f, w - 32f, 30f), address, UiSkin.TextField);

        if (GUI.Button(new Rect(x + 16f, y + 106f, w - 32f, 38f), "ХОСТ (сервер + игрок)", UiSkin.ButtonAccent))
        {
            nm.networkAddress = address;
            nm.StartHost();
        }

        if (GUI.Button(new Rect(x + 16f, y + 150f, w - 32f, 38f), "КЛИЕНТ (подключиться)", UiSkin.Button))
        {
            nm.networkAddress = address;
            nm.StartClient();
        }

        if (!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(x + 16f, y + 192f, w - 32f, 20f), status, UiSkin.Label);

        GUI.Label(new Rect(x + 16f, y + 210f, w - 32f, 18f), "кооп до 4: хост + клиенты по адресу", UiSkin.Small);
    }
}
