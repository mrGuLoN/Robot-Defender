using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Валюта и монетки. Монетка появляется на канвасе в экранной позиции убитого врага
/// и по DOTween летит к счётчику, после чего начисляет валюту.
/// </summary>
public class CurrencySystem : MonoBehaviour
{
    public static CurrencySystem Instance { get; private set; }

    [Header("Ссылки (необязательно — создаются автоматически)")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private TMP_Text _currencyText;
    [SerializeField] private Sprite _coinSprite;

    [Header("Настройки")]
    [SerializeField] private Vector2 _hudOffset = new Vector2(-30f, -30f);
    [SerializeField] private float _coinFlightDuration = 0.6f;
    [SerializeField] private float _coinSize = 56f;

    private int _balance;

    public int Balance => _balance;

    public event Action<int> OnBalanceChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureHud();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void AddCurrency(int amount, Vector3 worldPosition)
    {
        if (amount <= 0)
            return;

        if (Instance == null)
        {
            var go = new GameObject("CurrencyHUD");
            go.AddComponent<CurrencySystem>();
        }

        Instance.SpawnCoin(worldPosition, amount);
    }

    private void EnsureHud()
    {
        if (_canvas == null)
            _canvas = CreateCanvas();

        if (_currencyText == null)
            _currencyText = CreateCurrencyText(_canvas);

        if (_coinSprite == null)
            _coinSprite = CreateCoinSprite();

        UpdateText();
    }

    private static Canvas CreateCanvas()
    {
        var go = new GameObject("CurrencyHUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        return canvas;
    }

    private TMP_Text CreateCurrencyText(Canvas canvas)
    {
        var go = new GameObject("CurrencyText", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = _hudOffset;
        rt.sizeDelta = new Vector2(240f, 80f);

        var text = go.GetComponent<TextMeshProUGUI>();
        text.fontSize = 48f;
        text.alignment = TextAlignmentOptions.MidlineRight;
        text.color = new Color(1f, 0.85f, 0.25f, 1f);
        text.raycastTarget = false;
        text.text = "0";

        return text;
    }

    private void UpdateText()
    {
        if (_currencyText != null)
            _currencyText.text = _balance.ToString();
    }

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        _balance += amount;
        UpdateText();
        OnBalanceChanged?.Invoke(_balance);

        if (_currencyText != null)
        {
            var rt = _currencyText.rectTransform;
            rt.DOKill();
            rt.localScale = Vector3.one;
            rt.DOPunchScale(Vector3.one * 0.25f, 0.25f, 5, 0.5f);
        }
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || _balance < amount)
            return false;

        _balance -= amount;
        UpdateText();
        OnBalanceChanged?.Invoke(_balance);
        return true;
    }

    public void SpawnCoin(Vector3 worldPosition, int amount)
    {
        EnsureHud();

        var start = WorldToScreen(worldPosition);
        var end = RectTransformUtility.WorldToScreenPoint(null, _currencyText.rectTransform.position);

        var go = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(_canvas.transform, false);
        rt.sizeDelta = new Vector2(_coinSize, _coinSize);
        rt.position = start;

        var image = go.GetComponent<Image>();
        image.sprite = _coinSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        var sequence = DOTween.Sequence();
        sequence.Append(rt.DOMove((Vector3)start + Vector3.up * 40f, 0.12f).SetEase(Ease.OutQuad));
        sequence.Append(rt.DOMove(end, _coinFlightDuration).SetEase(Ease.InQuad));
        sequence.OnComplete(() =>
        {
            if (go != null)
                Destroy(go);

            Add(amount);
        });
    }

    private static Vector2 WorldToScreen(Vector3 worldPosition)
    {
        var camera = Camera.main;
        return camera != null ? camera.WorldToScreenPoint(worldPosition) : worldPosition;
    }

    private static Sprite CreateCoinSprite()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var center = new Vector2(size / 2f, size / 2f);
        float outer = size / 2f - 1f;
        float inner = outer * 0.7f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);

                Color color;
                if (distance > outer)
                    color = Color.clear;
                else if (distance > inner)
                    color = new Color(0.85f, 0.55f, 0.08f, 1f);
                else
                    color = new Color(1f, 0.82f, 0.2f, 1f);

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}