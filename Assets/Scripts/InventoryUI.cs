using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Инвентарь на Tab: список предметов, вес, общая стоимость. Без префабов, всё кодом.
public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance;

    Inventory inventory;
    ThirdPersonPlayer player;
    Canvas canvas;
    RectTransform listRoot;
    Text header;
    Text footer;
    bool open;

    public static InventoryUI Create(Inventory inv, ThirdPersonPlayer p)
    {
        GameObject go = new GameObject("InventoryUI");
        InventoryUI ui = go.AddComponent<InventoryUI>();
        ui.inventory = inv;
        ui.player = p;
        ui.Build();
        Instance = ui;
        return ui;
    }

    static Font GetFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        return f;
    }

    void Build()
    {
        Font font = GetFont();

        GameObject canvasGo = new GameObject("InvCanvas");
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasGo.transform.SetParent(transform, false);

        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        // затемнение
        GameObject bg = new GameObject("Dim");
        bg.transform.SetParent(canvasGo.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.72f);
        Stretch(bg.GetComponent<RectTransform>());

        // панель
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvasGo.transform, false);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.07f, 0.08f, 0.1f, 0.97f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1120f, 720f);
        panelRect.anchoredPosition = Vector2.zero;

        // заголовок
        header = MakeText(panel.transform, font, "ИНВЕНТАРЬ", 32, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.35f));
        RectTransform hr = header.rectTransform;
        hr.anchorMin = new Vector2(0f, 1f);
        hr.anchorMax = new Vector2(1f, 1f);
        hr.sizeDelta = new Vector2(-40f, 60f);
        hr.anchoredPosition = new Vector2(0f, -40f);

        // список
        GameObject listGo = new GameObject("List");
        listGo.transform.SetParent(panel.transform, false);
        listRoot = listGo.AddComponent<RectTransform>();
        listRoot.anchorMin = new Vector2(0f, 0f);
        listRoot.anchorMax = new Vector2(1f, 1f);
        listRoot.offsetMin = new Vector2(30f, 90f);
        listRoot.offsetMax = new Vector2(-30f, -80f);

        // футер
        footer = MakeText(panel.transform, font, "", 20, TextAnchor.MiddleCenter, new Color(0.75f, 0.85f, 0.95f));
        RectTransform fr = footer.rectTransform;
        fr.anchorMin = new Vector2(0f, 0f);
        fr.anchorMax = new Vector2(1f, 0f);
        fr.sizeDelta = new Vector2(-40f, 50f);
        fr.anchoredPosition = new Vector2(0f, 40f);

        canvasGo.SetActive(false);
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    Text MakeText(Transform parent, Font font, string text, int size, TextAnchor anchor, Color color)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public void Toggle()
    {
        open = !open;
        canvas.gameObject.SetActive(open);

        if (open)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Refresh();
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void Refresh()
    {
        if (canvas == null || listRoot == null) return;

        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        if (inventory == null) return;

        Font font = GetFont();
        float rowH = 62f;
        float y = 0f;

        for (int i = 0; i < inventory.slots.Count; i++)
        {
            InventorySlot slot = inventory.slots[i];

            GameObject row = new GameObject("Row");
            row.transform.SetParent(listRoot, false);
            RectTransform rr = row.AddComponent<RectTransform>();
            rr.anchorMin = new Vector2(0f, 1f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.pivot = new Vector2(0.5f, 1f);
            rr.sizeDelta = new Vector2(0f, rowH - 6f);
            rr.anchoredPosition = new Vector2(0f, -y);

            Image rowBg = row.AddComponent<Image>();
            rowBg.color = new Color(LootBag.RarityColor(slot.item.rarity).r * 0.35f,
                                    LootBag.RarityColor(slot.item.rarity).g * 0.35f,
                                    LootBag.RarityColor(slot.item.rarity).b * 0.35f, 0.9f);

            Text name = MakeText(row.transform, font, slot.item.name, 22, TextAnchor.MiddleLeft, Color.white);
            RectTransform nr = name.rectTransform;
            nr.anchorMin = new Vector2(0f, 0f);
            nr.anchorMax = new Vector2(0.5f, 1f);
            nr.offsetMin = new Vector2(16f, 0f);
            nr.offsetMax = new Vector2(0f, 0f);

            string info = "$" + slot.item.value + "   ·   " + (slot.item.weight * slot.count) + " г";
            if (slot.count > 1) info = "×" + slot.count + "   " + info;

            Text right = MakeText(row.transform, font, info, 18, TextAnchor.MiddleRight, new Color(1f, 0.86f, 0.4f));
            RectTransform rr2 = right.rectTransform;
            rr2.anchorMin = new Vector2(0.5f, 0f);
            rr2.anchorMax = new Vector2(1f, 1f);
            rr2.offsetMin = new Vector2(0f, 0f);
            rr2.offsetMax = new Vector2(-16f, 0f);

            y += rowH;
        }

        int w = inventory.GetCurrentWeight();
        int max = inventory.maxWeight;
        header.text = "ИНВЕНТАРЬ";
        footer.text = "Вес: " + w + " / " + max + " г      Стоимость: $" + inventory.GetTotalValue() + "      [Tab] закрыть";

        if (inventory.slots.Count == 0)
        {
            Text empty = MakeText(listRoot, font, "Пусто — иди вскрывай контейнеры", 20, TextAnchor.UpperCenter, new Color(0.6f, 0.65f, 0.7f));
            RectTransform er = empty.rectTransform;
            er.anchorMin = new Vector2(0f, 1f);
            er.anchorMax = new Vector2(1f, 1f);
            er.sizeDelta = new Vector2(0f, 40f);
            er.anchoredPosition = Vector2.zero;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) Toggle();
    }
}
