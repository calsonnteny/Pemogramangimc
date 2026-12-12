using System;
using UnityEngine;

public class CarHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float Health { get; private set; }
    public bool IsDead { get { return Health <= 0f; } }

    public event Action OnDied;
    public event Action<float> OnDamaged;

    void Awake() { Health = maxHealth; }

    public void TakeDamage(float dmg)
    {
        if (IsDead) return;
        Health = Mathf.Max(0f, Health - dmg);
        if (OnDamaged != null) OnDamaged(dmg);
        if (Health <= 0f && OnDied != null) OnDied();
    }
}
