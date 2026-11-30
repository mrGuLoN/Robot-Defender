using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] private int _maxHealth = 100;
    [SerializeField] private float _invulnerabilityDuration = 0.7f;

    [Header("Визуал для тряски и цвета")]
    [Tooltip("Если пусто — берётся transform")]
    [SerializeField] private Transform _visual;
    [Tooltip("Если пусто — ищется в детях")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [Tooltip("Если пусто и нет SpriteRenderer — ищется в детях")]
    [SerializeField] private Renderer _renderer;

    [Header("Тряска")]
    [SerializeField] private float _shakeDuration = 0.25f;
    [SerializeField] private float _shakeStrength = 0.25f;
    [SerializeField] private int   _shakeVibrato  = 15;

    [Header("Цвет при уроне")]
    [SerializeField] private Color _damageColor = Color.red;
    [SerializeField] private float _damageColorDuration = 0.15f;

    [Header("UI (необязательно)")]
    [SerializeField] private Slider _healthSlider;
    [SerializeField] private Image  _fillImage;

    [Header("Цвета заливки")]
    [SerializeField] private Color _fullColor = new Color(0.85f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color _lowColor  = new Color(0.9f, 0.6f, 0.1f, 1f);

    [Header("Game Over")]
    [SerializeField] private GameObject _gameOverPanel;

    private int _currentHealth;
    private float _lastHitTime;
    private Color _baseColor = Color.white;
    private Button _gameOverButton;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth     => _maxHealth;
    public bool IsDead       => _currentHealth <= 0;

    public event Action<int, int> OnHealthChanged;

    private void Awake()
    {
        if (_visual == null) _visual = transform;

        if (_spriteRenderer == null && _renderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_spriteRenderer == null)
                _renderer = GetComponentInChildren<Renderer>();
        }

        if (_spriteRenderer != null)      _baseColor = _spriteRenderer.color;
        else if (_renderer != null && _renderer.material != null)
            _baseColor = _renderer.material.color;

        if (_gameOverPanel != null)
        {
            _gameOverPanel.SetActive(false);
            _gameOverButton = _gameOverPanel.GetComponentInChildren<Button>(true);
            if (_gameOverButton != null)
                _gameOverButton.onClick.AddListener(ReloadScene);
        }

        if (_healthSlider == null) CreateHud();
    }

    private void Start()
    {
        _currentHealth = _maxHealth;
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (_gameOverButton != null)
            _gameOverButton.onClick.RemoveListener(ReloadScene);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead) return;
        if (Time.time - _lastHitTime < _invulnerabilityDuration) return;

        _lastHitTime = Time.time;
        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        UpdateUI();

        PlayShake();
        PlayDamageFlash();

        if (_currentHealth == 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead) return;
        _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        UpdateUI();
    }

    private void PlayShake()
    {
        if (_visual == null) return;

        _visual.DOKill();
        _visual.localPosition = Vector3.zero;
        _visual.DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato, 90f, false, true);
    }

    private void PlayDamageFlash()
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.DOKill();
            _spriteRenderer.color = _damageColor;
            _spriteRenderer.DOColor(_baseColor, _damageColorDuration);
            return;
        }

        if (_renderer != null && _renderer.material != null)
        {
            var mat = _renderer.material;
            mat.DOKill();
            mat.color = _damageColor;
            mat.DOColor(_baseColor, _damageColorDuration);
        }
    }

    private void Die()
    {
        if (_gameOverPanel != null)
            _gameOverPanel.SetActive(true);
    }

    private void ReloadScene()
    {
        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex);
    }

    private void UpdateUI()
    {
        float t = _maxHealth > 0 ? (float)_currentHealth / _maxHealth : 0f;
        if (_healthSlider != null) _healthSlider.value = t;
        if (_fillImage != null)    _fillImage.color = Color.Lerp(_lowColor, _fullColor, t);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    private void CreateHud()
    {
        var canvasGo = new GameObject("HealthHUD Canvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        var bgGo = new GameObject("BarBackground", typeof(RectTransform), typeof(Image));
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.SetParent(canvas.transform, false);
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0f, 1f);
        bgRt.pivot     = new Vector2(0f, 1f);
        bgRt.anchoredPosition = new Vector2(30f, -30f);
        bgRt.sizeDelta = new Vector2(280f, 34f);
        bgGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        var fillAreaGo = new GameObject("FillArea", typeof(RectTransform));
        var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
        fillAreaRt.SetParent(bgGo.transform, false);
        fillAreaRt.anchorMin = new Vector2(0.05f, 0.2f);
        fillAreaRt.anchorMax = new Vector2(0.95f, 0.8f);
        fillAreaRt.offsetMin = fillAreaRt.offsetMax = Vector2.zero;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.SetParent(fillAreaGo.transform, false);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        _fillImage = fillGo.GetComponent<Image>();
        _fillImage.color = _fullColor;

        var slider = bgGo.AddComponent<Slider>();
        slider.fillRect      = fillRt;
        slider.targetGraphic = bgGo.GetComponent<Image>();
        slider.minValue      = 0f;
        slider.maxValue      = 1f;
        slider.value         = 1f;
        slider.interactable  = false;
        _healthSlider = slider;
    }
}