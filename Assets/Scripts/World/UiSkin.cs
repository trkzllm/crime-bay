using UnityEngine;

// Стили IMGUI в палитре игры: кнопки, поле ввода, панели, заголовки.
// Текстуры рисуются в рантайме, поэтому системный скин нигде не просвечивает.
public static class UiSkin
{
    static GUIStyle button;
    static GUIStyle buttonAccent;
    static GUIStyle textField;
    static GUIStyle panel;
    static GUIStyle title;
    static GUIStyle header;
    static GUIStyle label;
    static GUIStyle small;
    static GUIStyle warn;

    public static GUIStyle Button
    {
        get
        {
            if (button == null) button = Build(ButtonState(Palette.HudPanel, Palette.Wall, Palette.HudText), false);
            return button;
        }
    }

    public static GUIStyle ButtonAccent
    {
        get
        {
            if (buttonAccent == null) buttonAccent = Build(ButtonState(Palette.WallDark, Palette.HudAccent, Palette.HudAccent), true);
            return buttonAccent;
        }
    }

    public static GUIStyle TextField
    {
        get
        {
            if (textField == null)
            {
                textField = new GUIStyle(GUI.skin.textField);
                textField.fontSize = 15;
                textField.alignment = TextAnchor.MiddleLeft;
                textField.padding = new RectOffset(10, 10, 6, 6);
                textField.normal.background = Box(Palette.Shadow, Palette.Wall);
                textField.focused.background = Box(Palette.Shadow, Palette.HudAccent);
                textField.normal.textColor = Palette.HudText;
                textField.focused.textColor = Palette.HudText;
                textField.border = new RectOffset(4, 4, 4, 4);
            }
            return textField;
        }
    }

    public static GUIStyle Panel
    {
        get
        {
            if (panel == null)
            {
                panel = new GUIStyle(GUI.skin.box);
                panel.normal.background = Box(Palette.Alpha(Palette.HudPanel, 0.94f), Palette.Wall);
                panel.border = new RectOffset(4, 4, 4, 4);
            }
            return panel;
        }
    }

    public static GUIStyle Title
    {
        get
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label);
                title.fontSize = 46;
                title.fontStyle = FontStyle.Bold;
                title.normal.textColor = Palette.HudText;
                title.alignment = TextAnchor.MiddleLeft;
            }
            return title;
        }
    }

    public static GUIStyle Header
    {
        get
        {
            if (header == null)
            {
                header = new GUIStyle(GUI.skin.label);
                header.fontSize = 21;
                header.fontStyle = FontStyle.Bold;
                header.normal.textColor = Palette.HudAccent;
                header.alignment = TextAnchor.MiddleLeft;
            }
            return header;
        }
    }

    public static GUIStyle Label
    {
        get
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label);
                label.fontSize = 13;
                label.normal.textColor = Palette.HudDim;
            }
            return label;
        }
    }

    public static GUIStyle Small
    {
        get
        {
            if (small == null)
            {
                small = new GUIStyle(Label);
                small.fontSize = 12;
                small.normal.textColor = Palette.HudDim;
            }
            return small;
        }
    }

    public static GUIStyle Warn
    {
        get
        {
            if (warn == null)
            {
                warn = new GUIStyle(GUI.skin.label);
                warn.fontSize = 13;
                warn.fontStyle = FontStyle.Bold;
                warn.normal.textColor = Palette.HudBad;
            }
            return warn;
        }
    }

    static GUIStyle Build(Texture2D[] states, bool accent)
    {
        GUIStyle s = new GUIStyle(GUI.skin.button);
        s.fontSize = 17;
        s.fontStyle = FontStyle.Bold;
        s.alignment = TextAnchor.MiddleCenter;
        s.padding = new RectOffset(12, 12, 8, 8);
        s.border = new RectOffset(4, 4, 4, 4);

        s.normal.background = states[0];
        s.hover.background = states[1];
        s.active.background = states[2];
        s.focused.background = states[1];

        s.normal.textColor = Palette.HudText;
        s.hover.textColor = accent ? Palette.HudAccent : Palette.HudText;
        s.active.textColor = Palette.HudAccent;
        s.focused.textColor = Palette.HudText;

        return s;
    }

    // normal, hover, active: заливка + рамка
    static Texture2D[] ButtonState(Color fill, Color border, Color text)
    {
        return new[]
        {
            Box(fill, border),
            Box(Lighten(fill, 0.06f), Palette.HudAccent),
            Box(Lighten(fill, 0.1f), text)
        };
    }

    static Color Lighten(Color c, float amount)
    {
        return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
    }

    static Texture2D Box(Color fill, Color border)
    {
        const int size = 24;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                if (edge) { px[y * size + x] = border; continue; }

                // лёгкий вертикальный градиент, чтобы кнопка не была плоской заливкой
                float k = 1f - 0.12f * (y / (float)size);
                px[y * size + x] = new Color(fill.r * k, fill.g * k, fill.b * k, fill.a);
            }
        }

        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }
}
