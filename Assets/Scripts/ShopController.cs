using System.Collections.Generic;
using UnityEngine;

public class ShopController : MonoBehaviour
{
    [Header("Canvas и камера (необязательно)")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Camera _worldCamera;

    [Header("Оружие")]
    [SerializeField] private GunController _gun;

    [Header("Панели магазина")]
    [SerializeField] private RectTransform _damagePanel;
    [SerializeField] private RectTransform _fireRatePanel;
    [SerializeField] private RectTransform _sprayPanel;

    [Header("ShopView (необязательно — auto-find)")]
    [SerializeField] private ShopView _shopView;

    [Header("ShopUpgrades (необязательно — auto-find)")]
    [SerializeField] private ShopUpgrades _shopUpgrades;

    [Header("Внешний вид линий")]
    [SerializeField] private float  _lineThickness = 3f;
    [SerializeField] private Color  _lineColor     = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Sprite _lineSprite;
    [SerializeField] private bool   _sendToBack     = true;

    public Canvas        Canvas         => _canvas;
    public Camera        WorldCamera    => _worldCamera;
    public GunController Gun            => _gun;
    public RectTransform DamagePanel    => _damagePanel;
    public RectTransform FireRatePanel  => _fireRatePanel;
    public RectTransform SprayPanel     => _sprayPanel;
    public float         LineThickness  => _lineThickness;
    public Color         LineColor      => _lineColor;
    public Sprite        LineSprite     => _lineSprite;
    public bool          SendToBack     => _sendToBack;

    private bool _initialized;

    public void ShowAll()
    {
        EnsureInitialized();

        SetPanelsVisible(true);

        if (_shopView != null)
            _shopView.Redraw();

        if (_shopUpgrades != null)
        {
            _shopUpgrades.EnsureInitialized();
            _shopUpgrades.RefreshAll();
        }
    }

    public void HideAll()
    {
        EnsureInitialized();

        if (_shopView != null)
            _shopView.DestroyAllLines();
        else
            DestroyStrayLines();

        SetPanelsVisible(false);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        if (_canvas == null)      _canvas      = GetComponent<Canvas>();
        if (_canvas == null)      _canvas      = GetComponentInParent<Canvas>();
        if (_worldCamera == null) _worldCamera = Camera.main;

        if (_shopView == null)     _shopView     = GetComponent<ShopView>();
        if (_shopView == null)     _shopView     = GetComponentInChildren<ShopView>(true);
        if (_shopUpgrades == null) _shopUpgrades = GetComponent<ShopUpgrades>();
        if (_shopUpgrades == null) _shopUpgrades = GetComponentInChildren<ShopUpgrades>(true);
    }

    private void SetPanelsVisible(bool visible)
    {
        if (_damagePanel   != null) _damagePanel.gameObject.SetActive(visible);
        if (_fireRatePanel != null) _fireRatePanel.gameObject.SetActive(visible);
        if (_sprayPanel    != null) _sprayPanel.gameObject.SetActive(visible);
    }

    private void DestroyStrayLines()
    {
        if (_canvas == null) return;

        var toDestroy = new List<GameObject>();
        foreach (Transform child in _canvas.transform)
            if (child.name.StartsWith("Line_"))
                toDestroy.Add(child.gameObject);

        foreach (var go in toDestroy)
        {
            if (Application.isPlaying) Destroy(go);
            else                       DestroyImmediate(go);
        }
    }
}