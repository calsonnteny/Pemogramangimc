using System;
using UnityEngine;

public class FuelSystem : MonoBehaviour
{
    public float maxFuel = 100f;
    public float consumptionRate = 5f;   // per detik saat gas penuh (lihat catatan balancing)
    public float Fuel { get; private set; }
    public bool IsEmpty { get { return Fuel <= 0f; } }

    public event Action OnFuelEmpty;
    bool emptyFired;

    public void Init(float max, float rate)
    {
        maxFuel = max;
        consumptionRate = rate;
        Fuel = max;
        emptyFired = false;
    }

    public void Consume(float throttle01)
    {
        if (IsEmpty) return;
        Fuel = Mathf.Max(0f, Fuel - consumptionRate * Mathf.Abs(throttle01) * Time.deltaTime);
        if (Fuel <= 0f && !emptyFired)
        {
            emptyFired = true;
            if (OnFuelEmpty != null) OnFuelEmpty();
        }
    }

    public void Add(float amount)
    {
        Fuel = Mathf.Min(maxFuel, Fuel + amount);
        if (Fuel > 0f) emptyFired = false;
    }
}
