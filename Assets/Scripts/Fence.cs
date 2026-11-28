using UnityEngine;

// Скупщик: превращает сумку с добычей в деньги.
public class Fence : Interactable
{
    public override string Label(ThirdPersonPlayer p)
    {
        if (p.loot <= 0) return "Скупщик: принеси добычу из сейфов";
        return "[E] Сдать добычу ×" + p.loot + " — $" + p.lootValue;
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (p.loot <= 0) return;

        int sum = p.lootValue;
        int count = p.loot;
        p.loot = 0;
        p.lootValue = 0;
        p.money += sum;

        if (GameHub.I != null) GameHub.I.Notify("Скупщик заплатил $" + sum + " за " + count + " шт.");
    }
}
