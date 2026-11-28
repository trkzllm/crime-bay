using System.Collections.Generic;
using UnityEngine;

// Данные предмета (ссылка на глобальную таблицу)
public class ItemData
{
    public string id;
    public string name;
    public string category; // "valuables", "tools", "ammo", "medicine", "keycards"
    public string rarity; // "common", "uncommon", "rare", "epic", "legendary"
    public int value;
    public int weight; // в сотых долях кг
    public bool stackable;
    public string description;

    public ItemData(string i, string n, string c, string r, int v, int w, bool s, string d)
    {
        id = i;
        name = n;
        category = c;
        rarity = r;
        value = v;
        weight = w;
        stackable = s;
        description = d;
    }
}

// Каталог предметов (синглтон)
public static class ItemCatalog
{
    private static ItemData[] allItems;

    public static void Initialize()
    {
        allItems = new ItemData[]
        {
            // Ценности (Tier 3)
            new ItemData("gold_bar", "Золотой слиток", "valuables", "epic", 1200, 50, false,
                "Чистое золото 999 пробы"),
            new ItemData("diamond_large", "Крупный бриллиант", "valuables", "legendary", 3000, 10, false,
                "Редкий крупный камень"),
            new ItemData("silver_coins", "Серебряные монеты", "valuables", "uncommon", 180, 20, true,
                "Портативная ценность"),

            // Инструменты (Tier 1-2)
            new ItemData("lock_pick", "Отмычка", "tools", "common", 50, 5, false,
                "Для взлома простых замков"),
            new ItemData("hacking_device", "Хакер-прибор", "tools", "rare", 400, 15, false,
                "Взлом электронных замков"),

            // Ключи (Tier 2)
            new ItemData("keycard_lvl1", "Пропуск L1", "keycards", "rare", 400, 2, false,
                "Открывает двери первого уровня"),
            new ItemData("keycard_lvl2", "Пропуск L2", "keycards", "epic", 800, 2, false,
                "Открывает двери второго уровня"),

            // Медицина (Tier 1)
            new ItemData("first_aid_kit", "Аптечка", "medicine", "common", 100, 30, false,
                "Восстанавливает 50 HP"),
            new ItemData("stimpack", "Стимпак", "medicine", "rare", 250, 10, false,
                "Восстанавливает 100 HP и стамину"),

            // Боеприпасы (Tier 2)
            new ItemData("ammo_9mm", "Патроны 9мм (30 шт)", "ammo", "rare", 250, 40, true,
                "Для пистолета"),
            new ItemData("ammo_shotgun", "Дробь 12-го (20 шт)", "ammo", "epic", 400, 50, true,
                "Для дробовика"),

            // Документы (Tier 2-3)
            new ItemData("money_stack_1k", "Пачка $1000", "documents", "uncommon", 1000, 25, true,
                "Наличные деньги"),
            new ItemData("money_stack_5k", "Пачка $5000", "documents", "rare", 5000, 80, true,
                "Солидный куш"),

            // Прочее (Tier 1)
            new ItemData("junk_metal", "Металлолом", "junk", "common", 20, 100, true,
                "Продать за копейки"),
            new ItemData("rare_artifact", "Редкий артефакт", "valuables", "epic", 2000, 15, false,
                "Коллекционный предмет"),
        };
    }

    public static ItemData GetItem(string id)
    {
        Initialize();
        foreach (var item in allItems)
            if (item.id == id)
                return item;
        return null;
    }

    // Индексный доступ: по сети гоняем короткие int, а не строки.
    public static ItemData[] All
    {
        get { Initialize(); return allItems; }
    }

    public static int IndexOf(string id)
    {
        Initialize();
        for (int i = 0; i < allItems.Length; i++)
            if (allItems[i].id == id) return i;
        return -1;
    }

    public static ItemData GetByIndex(int index)
    {
        Initialize();
        if (index < 0 || index >= allItems.Length) return null;
        return allItems[index];
    }

    public static ItemData GetRandomTier(int tier)
    {
        Initialize();
        // Tier 0 = common, Tier 1 = uncommon/rare, Tier 2 = epic/legendary
        string[] rarities = tier switch
        {
            0 => new[] { "common", "uncommon" },
            1 => new[] { "uncommon", "rare" },
            2 => new[] { "epic", "legendary" },
            _ => new[] { "common" }
        };

        List<ItemData> candidates = new();
        foreach (var item in allItems)
            if (System.Array.Exists(rarities, r => r == item.rarity))
                candidates.Add(item);

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }
}
