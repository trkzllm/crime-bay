using UnityEngine;

// HUD боя: полоса здоровья, патроны, шкала розыска, прицел.
// Рисуется кодом, без UI-ассетов: прямоугольники и подписи через IMGUI.
public class CombatHUD : MonoBehaviour
{
    NetworkPlayer player;
    Texture2D white;

    GUIStyle small;
    GUIStyle value;
    GUIStyle warn;
    GUIStyle promptStyle;
    bool inventoryOpen;
    bool styles;

    void Update()
    {
        if (player == null || !player.isLocalPlayer) return;
        if (Input.GetKeyDown(KeyCode.Tab)) inventoryOpen = !inventoryOpen;
    }

    public void Bind(NetworkPlayer p)
    {
        player = p;
    }

    void EnsureStyles()
    {
        if (styles) return;
        styles = true;

        white = Texture2D.whiteTexture;

        small = new GUIStyle(GUI.skin.label);
        small.fontSize = 12;
        small.normal.textColor = Palette.HudDim;

        value = new GUIStyle(GUI.skin.label);
        value.fontSize = 19;
        value.fontStyle = FontStyle.Bold;
        value.normal.textColor = Palette.HudText;

        warn = new GUIStyle(GUI.skin.label);
        warn.fontSize = 13;
        warn.fontStyle = FontStyle.Bold;
        warn.normal.textColor = Palette.HudBad;

        promptStyle = new GUIStyle(GUI.skin.label);
        promptStyle.fontSize = 16;
        promptStyle.fontStyle = FontStyle.Bold;
        promptStyle.alignment = TextAnchor.MiddleCenter;
        promptStyle.clipping = TextClipping.Overflow;
        promptStyle.wordWrap = false;
        promptStyle.normal.textColor = Palette.HudText;
    }

    void Rect(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    void OnGUI()
    {
        if (player == null || !player.isLocalPlayer) return;
        EnsureStyles();

        float w = 330f;
        float h = 132f;
        float x = 20f;
        float y = Screen.height - h - 20f;

        // панель
        Rect(panel(x, y, w, h), Palette.Alpha(Palette.HudPanel, 0.78f));
        Rect(panel(x, y, 3.5f, h), Palette.Alpha(Palette.HudAccent, 0.9f));
        Rect(panel(x, y, w, 1f), Palette.Alpha(Palette.HudAccent, 0.35f));

        // здоровье
        float hp01 = Mathf.Clamp01(player.health / Mathf.Max(1f, player.maxHealth));
        Rect(panel(x + 16f, y + 14f, 200f, 12f), Palette.Alpha(Palette.Shadow, 0.95f));
        Rect(panel(x + 16f, y + 14f, 200f * hp01, 12f), Palette.Alpha(Color.Lerp(Palette.HudBad, Palette.HudGood, hp01), 1f));
        GUI.Label(new Rect(x + 226f, y + 6f, 90f, 24f), Mathf.CeilToInt(player.health) + " HP", value);

        // броня тонкой полосой под здоровьем
        if (player.armor > 0)
        {
            float ar = Mathf.Clamp01(player.armor / 100f);
            Rect(panel(x + 16f, y + 29f, 200f, 4f), Palette.Alpha(Palette.Shadow, 0.9f));
            Rect(panel(x + 16f, y + 29f, 200f * ar, 4f), Palette.Alpha(Palette.NeonCool, 0.95f));
        }

        // патроны и деньги
        GUI.Label(new Rect(x + 16f, y + 36f, 120f, 18f), "ПАТРОНЫ", small);
        GUI.Label(new Rect(x + 16f, y + 52f, 130f, 26f), player.ammo + " / " + player.magSize, value);

        GUI.Label(new Rect(x + 160f, y + 36f, 120f, 18f), "СЧЁТ", small);
        GUI.Label(new Rect(x + 160f, y + 52f, 160f, 26f), "$" + player.money, value);

        // розыск: пять клеток
        GUI.Label(new Rect(x + 16f, y + 84f, 120f, 18f), "РОЗЫСК", small);
        for (int i = 0; i < 5; i++)
        {
            Rect(panel(x + 16f + i * 26f, y + 104f, 20f, 14f),
                i < player.wanted ? Palette.Alpha(Palette.HudBad, 0.95f) : Palette.Alpha(Palette.WallDark, 0.95f));
        }

        if (player.wanted >= 4)
            GUI.Label(new Rect(x + 16f, y - 24f, 300f, 22f), "ПОЛИЦИЯ ОХОТИТСЯ", warn);

        // подсказка взаимодействия и добыча
        if (!string.IsNullOrEmpty(player.prompt))
            GUI.Label(new Rect(Screen.width * 0.5f - 240f, Screen.height * 0.62f, 480f, 26f), player.prompt, promptStyle);

        if (player.inventory.Count > 0)
        {
            int total = 0;
            int cost = 0;
            for (int i = 0; i < player.inventory.Count; i++)
            {
                total += player.inventory[i].count;
                ItemData item = ItemCatalog.GetByIndex(player.inventory[i].itemIndex);
                if (item != null) cost += item.value * player.inventory[i].count;
            }

            GUI.Label(new Rect(x + 16f, y - 46f, 300f, 20f), "добыча: " + total + " • ≈$" + cost + "   [Tab]", small);
        }

        if (player.raids > 0)
            GUI.Label(new Rect(x + 16f, y - 66f, 300f, 20f), "вынесено рейдов: " + player.raids, small);

        if (inventoryOpen) DrawInventory();

        if (player.raidCard && player.raidCardTimer > 0f) DrawRaidCard();

        // эвакуация: полоса прогресса, пока стоишь в зоне
        if (player.evacProgress > 0.01f)
        {
            float bw = 320f;
            float bx = Screen.width * 0.5f - bw * 0.5f;
            float by = Screen.height * 0.7f;

            Rect(panel(bx, by, bw, 16f), Palette.Alpha(Palette.Shadow, 0.9f));
            Rect(panel(bx, by, bw * Mathf.Clamp01(player.evacProgress), 16f), Palette.Alpha(Palette.NeonCyan, 0.95f));
            GUI.Label(new Rect(bx, by - 24f, bw, 22f),
                "ЭВАКУАЦИЯ " + Mathf.RoundToInt(player.evacProgress * 100f) + "%" + (player.wanted > 0 ? " (под розыском дольше)" : ""),
                promptStyle);
        }

        // прицел
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        Color cross = Palette.Alpha(Palette.HudText, 0.8f);
        Rect(panel(cx - 1f, cy - 1f, 2f, 2f), cross);
        Rect(panel(cx - 9f, cy - 0.5f, 6f, 1f), Palette.Alpha(Palette.HudText, 0.45f));
        Rect(panel(cx + 3f, cy - 0.5f, 6f, 1f), Palette.Alpha(Palette.HudText, 0.45f));
        Rect(panel(cx - 0.5f, cy - 9f, 1f, 6f), Palette.Alpha(Palette.HudText, 0.45f));
        Rect(panel(cx - 0.5f, cy + 3f, 1f, 6f), Palette.Alpha(Palette.HudText, 0.45f));
    }

    static Rect panel(float x, float y, float w, float h)
    {
        return new Rect(x, y, w, h);
    }

    // Итоги рейда: короткая карточка после эвакуации или смерти.
    void DrawRaidCard()
    {
        float t = Mathf.Clamp01(player.raidCardTimer / 4.5f);
        float alpha = Mathf.Clamp01(t * 2.2f);

        float w = 460f;
        float h = 150f;
        float x = Screen.width * 0.5f - w * 0.5f;
        float y = Screen.height * 0.24f;

        Rect(panel(x, y, w, h), Palette.Alpha(Palette.HudPanel, 0.9f * alpha));
        Color accent = player.raidWin ? Palette.HudGood : Palette.HudBad;
        Rect(panel(x, y, w, 3f), Palette.Alpha(accent, alpha));

        GUIStyle head = new GUIStyle(UiSkin.Header);
        head.normal.textColor = accent;
        head.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x + 20f, y + 16f, w - 40f, 32f),
            player.raidWin ? "РЕЙД ЗАВЕРШЁН" : "ТЫ ПОГИБ", head);

        GUIStyle money = new GUIStyle(UiSkin.Title);
        money.fontSize = 34;
        money.alignment = TextAnchor.MiddleCenter;
        money.normal.textColor = Palette.HudText;
        GUI.Label(new Rect(x + 20f, y + 52f, w - 40f, 44f),
            (player.raidWin ? "+$" : "−$") + player.raidSum, money);

        GUIStyle line = new GUIStyle(UiSkin.Label);
        line.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x + 20f, y + 100f, w - 40f, 20f),
            "счёт $" + player.money + "   •   вынесено рейдов: " + player.raids, line);

        GUI.Label(new Rect(x + 20f, y + 122f, w - 40f, 18f),
            player.raidWin ? "добыча ушла скупщику" : "добыча потеряна, −20% денег", UiSkin.Small);
    }

    // Инвентарь на Tab: строки с редкостью, количеством и ценой.
    void DrawInventory()
    {
        float w = 380f;
        float x = Screen.width - w - 24f;
        float y = 90f;
        int rows = Mathf.Max(1, player.inventory.Count);
        float h = 96f + rows * 28f;

        GUI.Box(panel(x, y, w, h), GUIContent.none, UiSkin.Panel);
        Rect(panel(x + 1f, y + 1f, w - 2f, 3f), Palette.Alpha(Palette.HudAccent, 0.9f));

        GUI.Label(new Rect(x + 18f, y + 14f, w - 36f, 26f), "РЮКЗАК", UiSkin.Header);
        GUI.Label(new Rect(x + 18f, y + 44f, w - 36f, 18f),
            "счёт $" + player.money + " • буров " + player.drills, small);

        if (player.inventory.Count == 0)
        {
            GUI.Label(new Rect(x + 18f, y + 70f, w - 36f, 20f), "пусто — вскрой сейф и подбери сумку", small);
            return;
        }

        for (int i = 0; i < player.inventory.Count; i++)
        {
            InvSlotState slot = player.inventory[i];
            ItemData item = ItemCatalog.GetByIndex(slot.itemIndex);
            float rowY = y + 72f + i * 28f;

            Color rarity = NetWorld.RarityColor(item);
            Rect(panel(x + 18f, rowY + 5f, 4f, 16f), rarity);

            string name = item != null ? item.name : "?";
            int price = item != null ? item.value * slot.count : 0;

            GUI.Label(new Rect(x + 30f, rowY, 230f, 24f), name + " ×" + slot.count, value);
            GUI.Label(new Rect(x + w - 110f, rowY + 3f, 92f, 20f), "$" + price, small);
        }
    }
}
