using System.Collections.Generic;
using UnityEngine;

// Слот в сетке инвентаря
public class InventorySlot
{
    public ItemData item;
    public int count;

    public InventorySlot(ItemData i, int c = 1)
    {
        item = i;
        count = c;
    }

    public int GetWeight()
    {
        return item.weight * count;
    }
}

// Система инвентаря с весом и стаками
public class Inventory : MonoBehaviour
{
    public int maxWeight = 20;
    public List<InventorySlot> slots = new List<InventorySlot>();

    private int currentWeight;

    public int GetCurrentWeight()
    {
        currentWeight = 0;
        foreach (var slot in slots)
            currentWeight += slot.GetWeight();
        return currentWeight;
    }

    public int GetTotalValue()
    {
        int total = 0;
        foreach (var slot in slots)
            total += slot.item.value * slot.count;
        return total;
    }

    public bool TryAddItem(ItemData item, int count = 1)
    {
        int neededWeight = item.weight * count;
        if (GetCurrentWeight() + neededWeight > maxWeight)
        {
            GameHub.I.Notify("Инвентарь переполнен");
            return false;
        }

        // Попробовать сложить в существующий стак
        foreach (var slot in slots)
        {
            if (slot.item.id == item.id && slot.item.stackable)
            {
                slot.count += count;
                return true;
            }
        }

        // Создать новый слот
        slots.Add(new InventorySlot(item, count));
        return true;
    }

    public void RemoveItem(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < slots.Count)
            slots.RemoveAt(slotIndex);
    }

    public void Clear()
    {
        slots.Clear();
    }
}
