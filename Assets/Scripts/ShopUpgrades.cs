using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUpgrades : MonoBehaviour
{
    [SerializeField] private ShopController _shop;

    [Header("Стартовые стоимости и множители")]
    [SerializeField] private int   _damageBaseCost   = 50;
    [SerializeField] private float _damageCostMult   = 1.8f;
    [SerializeField] private int   _fireRateBaseCost = 75;
    [SerializeField] private float _fireRateCostMult = 1.8f;
    [SerializeField] private int   _pelletBaseCost   = 100;
    [SerializeField] private float _pelletCostMult   = 2.0f;

    [Header("Базовые характеристики (если игрок не найден)")]
    [SerializeField] private int   _damageBase   = 1;
    [SerializeField] private float _fireRateBase = 2f;
    [SerializeField] private int   _pelletBase   = 1;

    [Header("Игровые объекты (auto-find если пусто)")]
    [SerializeField] private PlayerShooter    _playerShooter;
    [SerializeField] private PLayerController _playerController;

    private const int MaxLevel = 5;

    private int _damageLevel, _fireRateLevel, _pelletLevel;

    private Button   _damageBtn, _fireRateBtn, _pelletBtn;
    private TMP_Text _damageCostTxt, _fireRateCostTxt, _pelletCostTxt;
    private Slider   _damageSlider, _fireRateSlider, _pelletSlider;

    private bool _initialized;

    public void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        if (_shop == null) _shop = GetComponent<ShopController>();

        AutoFindSceneRefs();
        ReadBaseFromPlayer();

        BindPanel(_shop.DamagePanel,   out _damageBtn,   out _damageCostTxt,   out _damageSlider);
        BindPanel(_shop.FireRatePanel, out _fireRateBtn, out _fireRateCostTxt, out _fireRateSlider);
        BindPanel(_shop.SprayPanel,    out _pelletBtn,   out _pelletCostTxt,   out _pelletSlider);

        if (_damageBtn   != null) _damageBtn.onClick.AddListener(BuyDamage);
        if (_fireRateBtn != null) _fireRateBtn.onClick.AddListener(BuyFireRate);
        if (_pelletBtn   != null) _pelletBtn.onClick.AddListener(BuyPellet);

        if (CurrencySystem.Instance != null)
            CurrencySystem.Instance.OnBalanceChanged += HandleBalanceChanged;
    }

    private void OnDestroy()
    {
        if (_damageBtn   != null) _damageBtn.onClick.RemoveListener(BuyDamage);
        if (_fireRateBtn != null) _fireRateBtn.onClick.RemoveListener(BuyFireRate);
        if (_pelletBtn   != null) _pelletBtn.onClick.RemoveListener(BuyPellet);

        if (CurrencySystem.Instance != null)
            CurrencySystem.Instance.OnBalanceChanged -= HandleBalanceChanged;
    }

    private void AutoFindSceneRefs()
    {
        if (_playerShooter == null)
            _playerShooter = FindFirstObjectByType<PlayerShooter>(FindObjectsInactive.Include);
        if (_playerController == null)
            _playerController = FindFirstObjectByType<PLayerController>(FindObjectsInactive.Include);
    }

    private void ReadBaseFromPlayer()
    {
        if (_playerShooter != null)
        {
            _damageBase = _playerShooter.Damage;
            _pelletBase = _playerShooter.PelletCount;
        }
        if (_playerController != null)
        {
            _fireRateBase = _playerController.FireRate;
            if (_fireRateBase <= 0.0001f) _fireRateBase = 2f;
        }
    }

    private void BindPanel(RectTransform panel, out Button btn, out TMP_Text txt, out Slider slider)
    {
        btn = null; txt = null; slider = null;
        if (panel == null) return;

        btn = panel.GetComponentInChildren<Button>(true);
        if (btn != null) txt = btn.GetComponentInChildren<TMP_Text>(true);

        slider = panel.GetComponentInChildren<Slider>(true);
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = MaxLevel;
            slider.interactable = false;
        }
    }

    private void HandleBalanceChanged(int balance) => RefreshAll();

    private void BuyDamage()
    {
        Debug.Log("BuyDamage");
        if (_damageLevel >= MaxLevel) { RefreshAll(); return; }
        int cost = GetCost(_damageBaseCost, _damageCostMult, _damageLevel);
        if (CurrencySystem.Instance != null && CurrencySystem.Instance.TrySpend(cost))
        {
            _damageLevel++;
            ApplyUpgrades();
        }
        RefreshAll();
    }

    private void BuyFireRate()
    {
        Debug.Log("BuyFireRate");
        if (_fireRateLevel >= MaxLevel) { RefreshAll(); return; }
        int cost = GetCost(_fireRateBaseCost, _fireRateCostMult, _fireRateLevel);
        if (CurrencySystem.Instance != null && CurrencySystem.Instance.TrySpend(cost))
        {
            _fireRateLevel++;
            ApplyUpgrades();
        }
        RefreshAll();
    }

    private void BuyPellet()
    {
        Debug.Log("BuyPellet");
        if (_pelletLevel >= MaxLevel) { RefreshAll(); return; }
        int cost = GetCost(_pelletBaseCost, _pelletCostMult, _pelletLevel);
        if (CurrencySystem.Instance != null && CurrencySystem.Instance.TrySpend(cost))
        {
            _pelletLevel++;
            ApplyUpgrades();
        }
        RefreshAll();
    }

    private static int GetCost(int baseCost, float mult, int level)
        => Mathf.RoundToInt(baseCost * Mathf.Pow(mult, level));

    private void ApplyUpgrades()
    {
        if (_playerShooter != null)
        {
            _playerShooter.SetDamage(_damageBase + _damageLevel);
            _playerShooter.SetPelletCount(_pelletBase + _pelletLevel);
        }
        if (_playerController != null)
            _playerController.SetFireRate(_fireRateBase + _fireRateLevel);
    }

    public void RefreshAll()
    {
        EnsureInitialized();

        int balance = CurrencySystem.Instance != null ? CurrencySystem.Instance.Balance : 0;

        RefreshSlot(_damageBtn,   _damageCostTxt,   _damageSlider,
                    _damageLevel,   _damageBaseCost,   _damageCostMult,   balance);
        RefreshSlot(_fireRateBtn, _fireRateCostTxt, _fireRateSlider,
                    _fireRateLevel, _fireRateBaseCost, _fireRateCostMult, balance);
        RefreshSlot(_pelletBtn,   _pelletCostTxt,   _pelletSlider,
                    _pelletLevel,   _pelletBaseCost,   _pelletCostMult,   balance);
    }

    private void RefreshSlot(Button btn, TMP_Text txt, Slider slider,
                             int level, int baseCost, float mult, int balance)
    {
        bool maxed = level >= MaxLevel;
        int  cost  = maxed ? 0 : GetCost(baseCost, mult, level);

        if (txt != null)
            txt.text = maxed ? "MAX" : cost.ToString();

        if (btn != null)
            btn.interactable = !maxed && balance >= cost;

        if (slider != null)
        {
            slider.maxValue = MaxLevel;
            slider.value    = level;
        }
    }
}