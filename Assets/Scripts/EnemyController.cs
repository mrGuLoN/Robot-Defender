using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public static event Action<EnemyController> OnAnyCreated;
    public static event Action<EnemyController> OnAnyDied;

    private static readonly HashSet<EnemyController> _allEnemies = new();
    public static IReadOnlyCollection<EnemyController> All => _allEnemies;

    [SerializeField] private Rigidbody2D _rigidbody;

    [Header("Значение")]
    [SerializeField] private int _baseInt = 1;
    [SerializeField] private int _damagePerHit = 1;

    [Header("Отображение")]
    [Tooltip("Если не назначено — берётся первый TMP_Text в детях")]
    [SerializeField] private TMP_Text _text;

    [Tooltip("MeshRenderer или SpriteRenderer самого кубика (не текста)")]
    [SerializeField] private Renderer _renderer;

    [Header("Слияние")]
    [SerializeField] private float _mergeCooldown = 0.15f;

    [Header("Размер")]
    [SerializeField] private float _scaleStep = 0.1f;
    [SerializeField] private float _scaleDuration = 0.2f;

    [Header("Цвет по силе")]
    [SerializeField] private Gradient _colorGradient;

    [Header("Физика")]
    [Tooltip("Максимальная скорость тела (единиц/сек). Направление сохраняется, длина подрезается.")]
    [SerializeField] private float _maxSpeed = 2f;

    private int _currentInt;
    private int _rewardValue;
    private float _nextMergeTime;
    private int _lastParticleFrame = -1;
    private bool _initialized;
    private bool _isDead;
    private Material _materialInstances;

    public int BaseInt => _baseInt;
    public int CurrentInt => _currentInt;
    public bool IsDead => _isDead;

    private void Awake()
    {
        if (_rigidbody == null)
            _rigidbody = GetComponent<Rigidbody2D>();

        if (_text == null)
            _text = GetComponentInChildren<TMP_Text>(true);

        if (_renderer == null)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is MeshRenderer || r is SpriteRenderer)
                {
                    if (r.GetComponent<TMP_Text>() != null) continue;
                    _renderer = r;
                    break;
                }
            }
        }

        if (_renderer != null)
        {
            _renderer.material = Instantiate(_renderer.material);
            _materialInstances = _renderer.material;
        }
        else
        {
            Debug.LogError($"[Enemy] Renderer не найден на {gameObject.name}", this);
        }
    }

    private void Start()
    {
        if (_initialized) return;
        Init(_baseInt);
        SetScale();
    }

    private void OnDestroy()
    {
        _allEnemies.Remove(this);
    }

    private void FixedUpdate()
    {
        if (_rigidbody == null) return;

        Vector2 v = _rigidbody.linearVelocity;
        float sqr = v.sqrMagnitude;
        if (sqr > _maxSpeed * _maxSpeed)
        {
            _rigidbody.linearVelocity = v.normalized * _maxSpeed;
        }
    }

    private float ScaleFor(int value) => 1f + (value - 1) * _scaleStep;

    public void SetScale()
    {
        transform.DOKill();
        transform.localScale = Vector3.zero;
        transform.DOScale(Vector3.one * ScaleFor(_currentInt), _scaleDuration).SetEase(Ease.OutBounce);
    }

    public void Init(int value, int reward = -1)
    {
        _currentInt = Mathf.Max(0, value);
        _rewardValue = reward >= 0 ? reward : _currentInt;
        _initialized = true;
        _isDead = false;
        _nextMergeTime = Time.time + _mergeCooldown;

        SetCollidersEnabled(true);
        RefreshText();
        ApplyColor();

        _allEnemies.Add(this);

        OnAnyCreated?.Invoke(this);
    }

    private void RefreshText()
    {
        if (_text != null)
            _text.text = _currentInt.ToString();
    }

    private void ApplyColor()
    {
        if (_colorGradient == null)
        {
            Debug.LogWarning($"[Enemy] Градиент цвета не назначен на {gameObject.name}", this);
            return;
        }

        float t = Mathf.Clamp01(Mathf.Log10(Mathf.Max(1, _currentInt)) / 2f);
        Color color = _colorGradient.Evaluate(t);

        if (_renderer is SpriteRenderer spriteRenderer)
        {
            spriteRenderer.color = color;
            return;
        }

        if (_materialInstances != null)
            _materialInstances.SetColor(BaseColor, color);
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (var collider in GetComponentsInChildren<Collider2D>(true))
            collider.enabled = enabled;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_isDead) return;

        if (collision.gameObject.TryGetComponent<PlayerHealth>(out var playerHealth))
        {
            playerHealth.TakeDamage(_currentInt);
            Die(false);
            return;
        }

        if (Time.time < _nextMergeTime) return;
        if (!collision.gameObject.TryGetComponent<EnemyController>(out var other)) return;
        if (other == this || other._isDead) return;
        if (other._currentInt != _currentInt) return;

        MergeWith(other);
    }

    private void MergeWith(EnemyController other)
    {
        int mergedValue = _currentInt + other._currentInt;

        var myBody = GetComponent<Rigidbody2D>();
        var otherBody = other.GetComponent<Rigidbody2D>();
        Vector2 mergedVelocity = myBody != null && otherBody != null
            ? (myBody.linearVelocity + otherBody.linearVelocity) * 0.5f
            : Vector2.zero;

        var midpoint = (transform.position + other.transform.position) * 0.5f;

        var mergedGo = Instantiate(gameObject, midpoint, transform.rotation);
        mergedGo.transform.SetParent(transform.parent, true);

        var mergedController = mergedGo.GetComponent<EnemyController>();
        mergedController.Init(mergedValue);
        mergedController.SetScale();

        var mergedBody = mergedGo.GetComponent<Rigidbody2D>();
        if (mergedBody != null)
            mergedBody.linearVelocity = mergedVelocity;

        Die(false);
        other.Die(false);
    }

    public void ApplyParticleDamage(int damage, Vector3 force)
    {
        if (_isDead || Time.frameCount == _lastParticleFrame) return;
        _lastParticleFrame = Time.frameCount;
        TakeDamage(damage, force);
    }

    public void TakeDamage(int damage, Vector3 force)
    {
        if (_isDead || damage <= 0) return;

        _currentInt -= damage;

        if (_currentInt <= 0)
        {
            Die();
            return;
        }

        transform.DOKill();
        transform.DOScale(Vector3.one * ScaleFor(_currentInt), _scaleDuration).SetEase(Ease.OutBounce);
        _rigidbody.AddForce(force, ForceMode2D.Impulse);

        RefreshText();
        ApplyColor();
    }

    public void Die(bool reward = true)
    {
        if (_isDead) return;

        _isDead = true;
        _allEnemies.Remove(this);
        SetCollidersEnabled(false);

        OnAnyDied?.Invoke(this);

        if (reward)
            CurrencySystem.AddCurrency(_rewardValue, transform.position);

        transform.DOKill();
        transform.DOScale(Vector3.zero, _scaleDuration).SetEase(Ease.InBounce)
            .OnComplete(() => Destroy(gameObject));
    }
}