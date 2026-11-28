using UnityEngine;

// Оболочка игры: титул и пауза по Esc. Время не останавливаем — мир сетевой,
// но игрок отпускает курсор и читает управление.
public class GameShell : MonoBehaviour
{
    public static bool Paused { get; private set; }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        Paused = !Paused;

        if (Paused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Rect(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void OnGUI()
    {
        if (!Paused) return;

        Rect(panel(0f, 0f, Screen.width, Screen.height), Palette.Alpha(Palette.Shadow, 0.82f));

        float w = 460f;
        float x = Screen.width * 0.5f - w * 0.5f;
        float y = Screen.height * 0.5f - 235f;

        GUI.Box(panel(x, y, w, 470f), GUIContent.none, UiSkin.Panel);
        Rect(panel(x + 1f, y + 1f, w - 2f, 3f), Palette.Alpha(Palette.HudAccent, 0.95f));
        Rect(panel(x + 1f, y + 1f, 3f, 470f - 2f), Palette.Alpha(Palette.HudAccent, 0.35f));

        GUI.Label(new Rect(x + 32f, y + 24f, w - 64f, 58f), "CRIME BAY", UiSkin.Title);

        GUIStyle sub = new GUIStyle(UiSkin.Label);
        sub.fontSize = 15;
        sub.normal.textColor = Palette.HudAccent;
        GUI.Label(new Rect(x + 34f, y + 82f, w - 64f, 22f), "ограбление • погоня • эвакуация", sub);

        GUI.Label(new Rect(x + 34f, y + 116f, w - 64f, 20f), "WASD — движение, Shift — бег, Space — прыжок", UiSkin.Small);
        GUI.Label(new Rect(x + 34f, y + 136f, w - 64f, 20f), "ЛКМ — огонь, R — перезарядка, E — действие, Tab — рюкзак", UiSkin.Small);
        GUI.Label(new Rect(x + 34f, y + 156f, w - 64f, 20f), "Esc — пауза", UiSkin.Small);

        // громкости: эффекты, сирена, дождь
        GUI.Label(new Rect(x + 34f, y + 190f, 120f, 20f), "ЭФФЕКТЫ", UiSkin.Small);
        Sfx.SfxVolume = GUI.HorizontalSlider(new Rect(x + 150f, y + 196f, 240f, 16f), Sfx.SfxVolume, 0f, 1f);

        GUI.Label(new Rect(x + 34f, y + 216f, 120f, 20f), "СИРЕНА", UiSkin.Small);
        Sfx.SirenVolume = GUI.HorizontalSlider(new Rect(x + 150f, y + 222f, 240f, 16f), Sfx.SirenVolume, 0f, 1f);

        GUI.Label(new Rect(x + 34f, y + 242f, 120f, 20f), "ДОЖДЬ", UiSkin.Small);
        Sfx.AmbienceVolume = GUI.HorizontalSlider(new Rect(x + 150f, y + 248f, 240f, 16f), Sfx.AmbienceVolume, 0f, 1f);

        if (Event.current != null && Event.current.type == EventType.Used) { }

        Sfx.ApplyVolumes();

        if (GUI.Button(new Rect(x + 34f, y + 286f, w - 68f, 46f), "ПРОДОЛЖИТЬ", UiSkin.ButtonAccent))
        {
            Sfx.ApplyVolumes();
            Paused = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (GUI.Button(new Rect(x + 34f, y + 344f, w - 68f, 46f), "ВЫЙТИ ИЗ ИГРЫ", UiSkin.Button))
        {
            Application.Quit();
        }

        GUI.Label(new Rect(x + 34f, y + 408f, w - 68f, 20f), "пауза не останавливает сервер", UiSkin.Small);
    }

    static Rect panel(float x, float y, float w, float h)
    {
        return new Rect(x, y, w, h);
    }
}
