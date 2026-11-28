using System.Collections.Generic;
using UnityEngine;

// Кто умеет откликаться на тревогу: мгновенно оказаться на точке (телепорт)
// и ускориться. Сейчас это CopNet, позже — коп-игрок; сервис тревоги не знает,
// кто именно откликается, работает по интерфейсу.
public interface IResponder
{
    Vector3 Position { get; }
    bool CanWarp { get; }
    void Warp(Vector3 pos);
    void Boost(float seconds);
}

public static class Responders
{
    public static readonly List<IResponder> All = new List<IResponder>();

    public static void Register(IResponder r)
    {
        if (r != null && !All.Contains(r)) All.Add(r);
    }

    public static void Unregister(IResponder r)
    {
        if (r != null) All.Remove(r);
    }
}
