using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [SerializeField] private Button[] _goMenuButtons, _goGameButtons, _goShopButtons, _goOptionsButtons;
    [SerializeField] private MenuController _menuController;
    [SerializeField] private EnemySpawnerController _spawner;

    [Header("Способность 'Подброс'")]
    [SerializeField] private Button            _abilityButton;
    [SerializeField] private TMP_Text          _abilityLabel;
    [SerializeField] private AbilityController _ability;

    private readonly List<(Button button, UnityAction action)> _bindings = new();
    private bool _pendingStartWave;

    private void Start()
    {
        if (_menuController == null)
        {
            Debug.LogError("[UIController] MenuController не назначен", this);
            return;
        }

        Bind(_goMenuButtons, _menuController.GoToStartMenu);
        Bind(_goGameButtons, OnGameButtonClicked);
        Bind(_goShopButtons, _menuController.GoToMagazineMenu);
        Bind(_goOptionsButtons, _menuController.GoToOptionsMenu);

        _menuController.TransitionFinished += OnTransitionFinished;

        if (_spawner != null)
        {
            _spawner.WaveStarted += OnWaveStarted;
            _spawner.WaveCompleted += OnWaveCompleted;
        }

        if (_ability == null)
            _ability = FindFirstObjectByType<AbilityController>(FindObjectsInactive.Include);

        if (_abilityButton != null)
            _abilityButton.onClick.AddListener(OnAbilityClicked);

        UpdateGameButtonLabels();
    }

    private void OnDestroy()
    {
        foreach (var (button, action) in _bindings)
            if (button != null) button.onClick.RemoveListener(action);
        _bindings.Clear();

        if (_menuController != null)
            _menuController.TransitionFinished -= OnTransitionFinished;

        if (_spawner != null)
        {
            _spawner.WaveStarted -= OnWaveStarted;
            _spawner.WaveCompleted -= OnWaveCompleted;
        }

        if (_abilityButton != null)
            _abilityButton.onClick.RemoveListener(OnAbilityClicked);
    }

    private void Update()
    {
        if (_ability == null || _abilityButton == null) return;

        bool ready = _ability.IsReady;
        _abilityButton.interactable = ready;

        if (_abilityLabel != null)
            _abilityLabel.text = ready ? "UP!" : $"{_ability.Remaining:F1}";
    }

    private void OnAbilityClicked()
    {
        if (_ability != null)
            _ability.TryActivate();
    }

    private void Bind(Button[] buttons, UnityAction action)
    {
        if (buttons == null) return;
        foreach (var b in buttons)
        {
            if (b == null) continue;
            b.onClick.AddListener(action);
            _bindings.Add((b, action));
        }
    }

    private void OnGameButtonClicked()
    {
        _pendingStartWave = true;
        _menuController.GoToGame();
    }

    private void OnTransitionFinished(CameraState state)
    {
        if (state != CameraState.Game || !_pendingStartWave)
        {
            _abilityButton.gameObject.SetActive(false);
            return;
        }
        else 
        {
            _abilityButton.gameObject.SetActive(true);
        }
        

        _pendingStartWave = false;
        if (_spawner != null) _spawner.StartNextWave();
    }

    private void OnWaveStarted(int waveIndex, bool isBoss)
    {
        UpdateGameButtonLabels();
    }

    private void OnWaveCompleted(int waveIndex)
    {
        _menuController.GoToStartMenu();
        UpdateGameButtonLabels();
    }

    private void UpdateGameButtonLabels()
    {
        if (_spawner == null || _goGameButtons == null) return;
        string label = _spawner.HasPlayedAny ? "NEXT" : "START";
        foreach (var b in _goGameButtons)
        {
            if (b == null) continue;
            var text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
        }
    }

    public void SetButtonsInteractable(bool interactable)
    {
        if (_goMenuButtons != null) foreach (var b in _goMenuButtons) if (b) b.interactable = interactable;
        if (_goGameButtons != null) foreach (var b in _goGameButtons) if (b) b.interactable = interactable;
        if (_goShopButtons != null) foreach (var b in _goShopButtons) if (b) b.interactable = interactable;
        if (_goOptionsButtons != null) foreach (var b in _goOptionsButtons) if (b) b.interactable = interactable;
    }
}