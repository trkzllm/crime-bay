using System.Collections.Generic;
using UnityEngine;

// Базовый интерактивный объект: сейф, скупщик, магазин, убежище.
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    public float radius = 2.6f;

    protected virtual void Awake()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    protected virtual void OnDestroy()
    {
        All.Remove(this);
    }

    public abstract string Label(ThirdPersonPlayer p);

    public virtual void Use(ThirdPersonPlayer p) { }      // E
    public virtual void Alt(ThirdPersonPlayer p) { }      // F
    public virtual void Third(ThirdPersonPlayer p) { }    // G
    public virtual void Fourth(ThirdPersonPlayer p) { }   // H

    // Сейфы используют удержание? Нет: бур ставится одним нажатием.
    public virtual void Hold(ThirdPersonPlayer p, float dt) { }
}
