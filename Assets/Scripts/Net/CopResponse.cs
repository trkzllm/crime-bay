using System.Collections.Generic;
using Mirror;
using UnityEngine;

// Сервис отклика на тревогу: буст тем, кто рядом, и телепорт ближайшим.
// Телепорт работает без ограничения дистанции — в этом и смысл подкрепления.
// Ходит только через IResponder, поэтому годится и для ботов, и для копов-игроков.
public static class CopResponse
{
    static float lastGlobal;

    public static void Alarm(Vector3 pos, int warps, float boostSeconds)
    {
        if (!NetworkServer.active) return;
        if (Time.time - lastGlobal < 1.5f) return;
        lastGlobal = Time.time;

        List<IResponder> all = Responders.All;
        List<IResponder> sorted = new List<IResponder>();

        for (int i = 0; i < all.Count; i++)
        {
            IResponder r = all[i];
            if (r == null) continue;

            sorted.Add(r);
            if (Vector3.Distance(r.Position, pos) <= 60f) r.Boost(boostSeconds);
        }

        sorted.Sort((a, b) => Vector3.Distance(a.Position, pos).CompareTo(Vector3.Distance(b.Position, pos)));

        int warped = 0;
        for (int i = 0; i < sorted.Count && warped < warps; i++)
        {
            IResponder r = sorted[i];
            if (!r.CanWarp) continue;

            Vector3 ring = pos + new Vector3(Random.Range(-9f, 9f), 0.2f, Random.Range(-9f, 9f));
            r.Warp(ring);
            r.Boost(boostSeconds);
            warped++;
        }

        Debug.Log("[Cop] тревога " + pos.ToString("F1") + ": буст и телепорт, откликнулись " + warped + " из " + sorted.Count);
    }
}
