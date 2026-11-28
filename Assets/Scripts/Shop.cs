using UnityEngine;

// Магазин: патроны, броня, мини-бур и большой бур.
public class Shop : Interactable
{
    public int ammoPrice = 60;
    public int armorPrice = 250;

    public override string Label(ThirdPersonPlayer p)
    {
        return "[E] Патроны $" + ammoPrice +
               "   [F] Броня $" + armorPrice +
               "   [G] Мини-бур $" + DrillCatalog.MiniPrice +
               "   [H] Бур $" + DrillCatalog.BigPrice;
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (p.money < ammoPrice) { Notify("Не хватает денег"); return; }
        p.money -= ammoPrice;
        p.reserve += 24;
        Notify("+24 патрона");
    }

    public override void Alt(ThirdPersonPlayer p)
    {
        if (p.armor >= 100f) { Notify("Броня уже целая"); return; }
        if (p.money < armorPrice) { Notify("Не хватает денег"); return; }
        p.money -= armorPrice;
        p.armor = 100f;
        Notify("Броня надета");
    }

    public override void Third(ThirdPersonPlayer p)
    {
        if (p.money < DrillCatalog.MiniPrice) { Notify("Не хватает денег"); return; }
        p.money -= DrillCatalog.MiniPrice;
        p.miniDrills++;
        Notify("Куплен мини-бур");
    }

    public override void Fourth(ThirdPersonPlayer p)
    {
        if (p.money < DrillCatalog.BigPrice) { Notify("Не хватает денег"); return; }
        p.money -= DrillCatalog.BigPrice;
        p.bigDrills++;
        Notify("Куплен бур");
    }

    void Notify(string s)
    {
        if (GameHub.I != null) GameHub.I.Notify(s);
    }
}
