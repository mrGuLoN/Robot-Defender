using UnityEngine;

public class PlayerShooter : MonoBehaviour
{
    [SerializeField] private ParticleSystem _particles;
    [SerializeField] private int _damage      = 1;
    [SerializeField] private int _pelletCount = 1;

    public int Damage      => _damage;
    public int PelletCount => _pelletCount;

    private void Awake()
    {
        if (_particles == null)
            _particles = GetComponent<ParticleSystem>();

        if (_particles != null)
        {
            var emission = _particles.emission;
            emission.rateOverTime = 0f;
            emission.enabled      = false;
        }

        ApplyParticleShape();
    }

    public void Shoot()
    {
        if (_particles == null) return;
        _particles.Emit(_pelletCount);
    }

    public void SetDamage(int damage)
    {
        _damage = Mathf.Max(1, damage);
    }

    public void SetPelletCount(int count)
    {
        _pelletCount = Mathf.Max(1, count);
        ApplyParticleShape();
    }

    private void ApplyParticleShape()
    {
        if (_particles == null) return;

        var shape = _particles.shape;

        if (_pelletCount <= 1)
        {
            shape.shapeType = ParticleSystemShapeType.Sprite;
        }
        else
        {
            shape.shapeType       = ParticleSystemShapeType.Cone;
            shape.angle           = 10f + (_pelletCount - 2) * 5f;
            shape.radius          = 0.05f;
            shape.radiusThickness = 1f;
        }
    }

    private void OnParticleCollision(GameObject other)
    {
        if (other == null) return;

        var enemy = other.GetComponentInParent<EnemyController>();
        if (enemy != null)
            enemy.ApplyParticleDamage(_damage, new Vector3(Random.Range(-1f, 1f), 1f, 0f) * 11f * _damage);
    }
}