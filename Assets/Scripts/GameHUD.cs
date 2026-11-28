using UnityEngine;

// HUD на OnGUI: деньги, буры, добыча, здоровье, подписи над объектами.
public class GameHUD : MonoBehaviour
{
    GUIStyle sBig;
    GUIStyle sSmall;
    GUIStyle sCenter;
    GUIStyle sAmmo;
    GUIStyle sWanted;
    GUIStyle sFeed;
    GUIStyle sWorld;
    Texture2D white;
    int lastH;

    static readonly Vector3[] MarkPos =
    {
        new Vector3(-32f, 7.2f, 24f),
        new Vector3(18f, 5.2f, -26f),
        new Vector3(-12f, 4.6f, -30f),
        new Vector3(-36f, 6.6f, -20f),
        new Vector3(34f, 9.4f, 20f)
    };

    static readonly string[] MarkText = { "БАНК", "МАГАЗИН", "СКУПЩИК", "УБЕЖИЩЕ", "ПОЛИЦИЯ" };

    static readonly Color[] MarkColor =
    {
        new Color(1f, 0.82f, 0.42f),
        new Color(0.42f, 0.94f, 0.87f),
        new Color(1f, 0.86f, 0.35f),
        new Color(1f, 0.59f, 0.54f),
        new Color(0.47f, 0.7f, 1f)
    };

    void Awake()
    {
        white = Texture2D.whiteTexture;
    }

    void BuildStyles()
    {
        lastH = Screen.height;
        float k = lastH / 1080f;
        if (k < 0.6f) k = 0.6f;

        sBig = new GUIStyle(GUI.skin.label);
        sBig.fontSize = Mathf.RoundToInt(36f * k);
        sBig.fontStyle = FontStyle.Bold;
        sBig.normal.textColor = new Color(0.92f, 0.98f, 1f);

        sSmall = new GUIStyle(GUI.skin.label);
        sSmall.fontSize = Mathf.RoundToInt(15f * k);
        sSmall.normal.textColor = new Color(0.72f, 0.82f, 0.9f);

        sCenter = new GUIStyle(GUI.skin.label);
        sCenter.fontSize = Mathf.RoundToInt(19f * k);
        sCenter.alignment = TextAnchor.MiddleCenter;
        sCenter.normal.textColor = new Color(0.95f, 0.9f, 0.65f);

        sAmmo = new GUIStyle(GUI.skin.label);
        sAmmo.fontSize = Mathf.RoundToInt(34f * k);
        sAmmo.alignment = TextAnchor.MiddleRight;
        sAmmo.fontStyle = FontStyle.Bold;
        sAmmo.normal.textColor = new Color(0.95f, 0.95f, 0.9f);

        sWanted = new GUIStyle(GUI.skin.label);
        sWanted.fontSize = Mathf.RoundToInt(24f * k);
        sWanted.alignment = TextAnchor.MiddleCenter;
        sWanted.fontStyle = FontStyle.Bold;
        sWanted.normal.textColor = new Color(1f, 0.42f, 0.42f);

        sFeed = new GUIStyle(GUI.skin.label);
        sFeed.fontSize = Mathf.RoundToInt(14f * k);
        sFeed.alignment = TextAnchor.UpperRight;
        sFeed.normal.textColor = new Color(0.78f, 0.86f, 0.92f);

        sWorld = new GUIStyle(GUI.skin.label);
        sWorld.fontSize = Mathf.RoundToInt(14f * k);
        sWorld.alignment = TextAnchor.MiddleCenter;
        sWorld.fontStyle = FontStyle.Bold;
    }

    void OnGUI()
    {
        if (GameHub.I == null) return;
        ThirdPersonPlayer p = GameHub.I.player;
        if (p == null) return;
        if (lastH != Screen.height || sBig == null) BuildStyles();

        float k = lastH / 1080f;
        if (k < 0.6f) k = 0.6f;

        DrawWorldLabels(p, k);

        // ---------- деньги и добыча ----------
        Panel(new Rect(20f * k, 20f * k, 360f * k, 118f * k), new Color(0.03f, 0.04f, 0.06f, 0.68f));
        GUI.Label(new Rect(34f * k, 22f * k, 330f * k, 42f * k), "$" + p.money, sBig);
        GUI.Label(new Rect(34f * k, 64f * k, 330f * k, 24f * k),
            "добыча " + p.loot + " × $" + p.lootValue + "   ·   счёт $" + GameHub.I.account, sSmall);
        GUI.Label(new Rect(34f * k, 90f * k, 330f * k, 24f * k),
            "бур: " + p.bigDrills + "   ·   мини-бур: " + p.miniDrills, sSmall);

        // ---------- розыск ----------
        if (p.wanted > 0)
        {
            GUI.Label(new Rect(Screen.width * 0.5f - 200f * k, 16f * k, 400f * k, 34f * k),
                "РОЗЫСК " + p.wanted + " / 5", sWanted);
        }

        // ---------- здоровье ----------
        float barW = 300f * k;
        float barH = 16f * k;
        float by = Screen.height - 84f * k;
        Panel(new Rect(20f * k, by - 12f * k, barW + 30f * k, 76f * k), new Color(0.03f, 0.04f, 0.06f, 0.68f));
        Fill(new Rect(34f * k, by, barW, barH), p.hp / p.maxHp, new Color(0.85f, 0.26f, 0.3f));
        Fill(new Rect(34f * k, by + barH + 6f * k, barW, barH * 0.5f), p.armor / 100f, new Color(0.3f, 0.6f, 1f));
        GUI.Label(new Rect(34f * k, by + barH + 12f * k, 300f * k, 22f * k),
            "HP " + Mathf.CeilToInt(Mathf.Max(0f, p.hp)) + "   ·   Броня " + Mathf.CeilToInt(p.armor), sSmall);

        // ---------- патроны ----------
        GUI.Label(new Rect(Screen.width - 300f * k, Screen.height - 110f * k, 270f * k, 44f * k),
            p.ammo + " / " + p.reserve, sAmmo);

        // ---------- прицел ----------
        GUI.color = new Color(1f, 1f, 1f, 0.7f);
        GUI.DrawTexture(new Rect(Screen.width * 0.5f - 2f * k, Screen.height * 0.5f - 2f * k, 4f * k, 4f * k), white);
        GUI.color = Color.white;

        // ---------- подсказка ----------
        if (!string.IsNullOrEmpty(GameHub.I.prompt))
        {
            float w = 1100f * k;
            GUI.Label(new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height - 210f * k, w, 40f * k),
                GameHub.I.prompt, sCenter);
        }

        // ---------- лента ----------
        for (int i = 0; i < GameHub.I.feed.Count; i++)
        {
            GUI.Label(new Rect(Screen.width - 660f * k, (76f + i * 24f) * k, 620f * k, 24f * k),
                GameHub.I.feed[i], sFeed);
        }

        // ---------- арест / смерть ----------
        if (p.dead || p.arrested)
        {
            Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.15f, 0.01f, 0.03f, 0.42f));
            GUIStyle big = new GUIStyle(sBig);
            big.fontSize = Mathf.RoundToInt(64f * k);
            big.alignment = TextAnchor.MiddleCenter;
            big.normal.textColor = p.dead ? new Color(1f, 0.4f, 0.45f) : new Color(0.55f, 0.75f, 1f);
            GUI.Label(new Rect(0f, Screen.height * 0.42f, Screen.width, 90f * k),
                p.dead ? "ВЫ ПОГИБЛИ" : "АРЕСТ", big);
        }
    }

    void DrawWorldLabels(ThirdPersonPlayer p, float k)
    {
        Camera cam = GameHub.I != null ? GameHub.I.cam : null;
        if (cam == null) return;

        for (int i = 0; i < MarkPos.Length; i++)
            Label(cam, MarkPos[i], MarkText[i], MarkColor[i], false, 0f, k);

        for (int i = 0; i < Interactable.All.Count; i++)
        {
            DrillSite site = Interactable.All[i] as DrillSite;
            if (site == null) continue;

            string text = site.title;
            float prog = 0f;
            bool showBar = false;

            if (site.opened)
            {
                text += " · вскрыт";
            }
            else if (site.device != null)
            {
                prog = site.Progress01;
                text += " · " + Mathf.RoundToInt(prog * 100f) + "%";
                showBar = true;
            }

            Label(cam, site.transform.position + Vector3.up * 1.5f, text, new Color(1f, 0.85f, 0.45f), showBar, prog, k);
        }
    }

    void Label(Camera cam, Vector3 world, string text, Color color, bool bar, float progress, float k)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z < 1f || sp.z > 95f) return;

        Vector3 origin = cam.transform.position;
        Vector3 dir = world - origin;
        float len = dir.magnitude;
        if (len > 0.2f)
        {
            RaycastHit hit;
            if (Physics.Raycast(origin, dir / len, out hit, len - 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (GameHub.I.player != null && !hit.transform.IsChildOf(GameHub.I.player.transform)) return;
            }
        }

        float alpha = Mathf.Clamp(1.4f - sp.z / 95f, 0.25f, 1f);
        float y = Screen.height - sp.y;

        GUIStyle st = new GUIStyle(sWorld);
        st.normal.textColor = new Color(color.r, color.g, color.b, alpha);

        Vector2 size = st.CalcSize(new GUIContent(text));
        Rect plate = new Rect(sp.x - size.x * 0.5f - 8f * k, y - size.y - 6f * k, size.x + 16f * k, size.y + 12f * k);

        Panel(plate, new Color(0.03f, 0.04f, 0.06f, 0.55f * alpha));
        GUI.Label(plate, text, st);

        if (bar)
        {
            Rect bg = new Rect(sp.x - 60f * k, y + 4f * k, 120f * k, 5f * k);
            Panel(bg, new Color(0f, 0f, 0f, 0.55f * alpha));
            Panel(new Rect(bg.x, bg.y, bg.width * Mathf.Clamp01(progress), bg.height),
                new Color(1f, 0.78f, 0.3f, 0.9f * alpha));
        }
    }

    void Panel(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    void Fill(Rect r, float frac, Color c)
    {
        frac = Mathf.Clamp01(frac);
        Panel(r, new Color(0f, 0f, 0f, 0.55f));
        Panel(new Rect(r.x, r.y, r.width * frac, r.height), c);
    }
}
