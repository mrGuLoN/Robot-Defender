using System;
using System.Collections.Generic;
using UnityEngine;

public class AbilityController : MonoBehaviour
{
    [SerializeField] private float _cooldown    = 10f;
    [SerializeField] private float _upwardForce = 18f;

    private float _nextAvailable;

    public float Cooldown   => _cooldown;
    public float Remaining  => Mathf.Max(0f, _nextAvailable - Time.time);
    public bool  IsReady    => Time.time >= _nextAvailable;
    public float Progress01 => _cooldown > 0.01f ? 1f - Mathf.Clamp01(Remaining / _cooldown) : 1f;

    public event Action OnActivated;

    public bool TryActivate()
    {
        if (!IsReady) return false;
        _nextAvailable = Time.time + _cooldown;

        var snapshot = new List<EnemyController>(EnemyController.All);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var enemy = snapshot[i];
            if (enemy == null || enemy.IsDead) continue;

            var rb = enemy.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.AddForce(Vector2.up * _upwardForce, ForceMode2D.Impulse);
        }

        OnActivated?.Invoke();
        return true;
    }
}