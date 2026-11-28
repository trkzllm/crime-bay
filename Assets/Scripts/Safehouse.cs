using UnityEngine;

// Убежище: наличные на счёт (переживают арест и смерть), снятие обратно.
public class Safehouse : Interactable
{
    public override string Label(ThirdPersonPlayer p)
    {
        int acc = GameHub.I != null ? GameHub.I.account : 0;
        return "[E] На счёт — $" + p.money + "    [F] Со счёта — $" + acc;
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (p.money <= 0) { Notify("Нечего класть"); return; }
        GameHub.I.account += p.money;
        p.money = 0;
        Notify("На счёте: $" + GameHub.I.account);
    }

    public override void Alt(ThirdPersonPlayer p)
    {
        if (GameHub.I.account <= 0) { Notify("Счёт пуст"); return; }
        p.money += GameHub.I.account;
        GameHub.I.account = 0;
        Notify("Снято со счёта");
    }

    void Notify(string s)
    {
        if (GameHub.I != null) GameHub.I.Notify(s);
    }
}
