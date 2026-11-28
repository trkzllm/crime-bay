using System.Collections.Generic;
using UnityEngine;

// Наборы лута по уровням. Ссылаются на ItemCatalog по id.
public static class LootCatalog
{
    static ItemData[] _tier1;
    static ItemData[] _tier2;
    static ItemData[] _tier3;

    public static ItemData[] Tier1
    {
        get
        {
            if (_tier1 == null) _tier1 = Build("junk_metal", "silver_coins", "first_aid_kit", "lock_pick");
            return _tier1;
        }
    }

    public static ItemData[] Tier2
    {
        get
        {
            if (_tier2 == null) _tier2 = Build("ammo_9mm", "hacking_device", "keycard_lvl1", "money_stack_1k", "stimpack");
            return _tier2;
        }
    }

    public static ItemData[] Tier3
    {
        get
        {
            if (_tier3 == null) _tier3 = Build("gold_bar", "diamond_large", "rare_artifact", "money_stack_5k", "keycard_lvl2");
            return _tier3;
        }
    }

    static ItemData[] Build(params string[] ids)
    {
        List<ItemData> list = new List<ItemData>();
        for (int i = 0; i < ids.Length; i++)
        {
            ItemData item = ItemCatalog.GetItem(ids[i]);
            if (item != null) list.Add(item);
        }
        return list.ToArray();
    }

    public static ItemData RandomFrom(ItemData[] set)
    {
        if (set == null || set.Length == 0) return null;
        return set[Random.Range(0, set.Length)];
    }
}
