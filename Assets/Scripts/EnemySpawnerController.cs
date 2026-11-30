using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EnemySpawnerController : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private EnemyController _enemyPrefab;
    

    [Header("Базовая волна 1")]
    [SerializeField] private int _baseEnemyCount = 5;
    [SerializeField] private int _basePower = 10;

    [Header("Прогрессия")]
    [SerializeField] private int _enemyCountStep = 1;
    [SerializeField] private int _powerStep = 1;
    [SerializeField] private int _bossEveryNWaves = 5;

    [Header("Бюджет замен")]
    [SerializeField] private int _extraRespawns = 10;
    [SerializeField] private int _replacementPower = 1;

    [Header("Область спавна")]
    [SerializeField] private Transform _minPoint, _maxPoint;
  

    [Header("Unity Events")]
    [SerializeField] private UnityEvent<int, bool> _onWaveStarted;
    [SerializeField] private UnityEvent<int> _onWaveCompleted;

    public event Action<int, bool> WaveStarted;
    public event Action<int> WaveCompleted;

    private readonly HashSet<EnemyController> _alive = new();
    private int _waveIndex;
    private int _spawnedTotal;
    private int _totalBudget;
    private int _targetOnField;
    private int _replacementPowerCurrent;
    private bool _waveActive;
    private bool _isBossWave;

    public bool IsWaveActive => _waveActive;
    public int WaveIndex => _waveIndex;
    public int AliveCount => _alive.Count;
    public bool HasPlayedAny => _waveIndex > 0;
    public bool IsBossWave => _isBossWave;
    private List<EnemyController> _enemyControllers = new();

    private void OnEnable()
    {
        EnemyController.OnAnyCreated += HandleEnemyCreated;
        EnemyController.OnAnyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        EnemyController.OnAnyCreated -= HandleEnemyCreated;
        EnemyController.OnAnyDied -= HandleEnemyDied;
    }

    public void StartNextWave()
    {
        if (_waveActive) return;
        _waveIndex++;
        StartWave(_waveIndex);
    }

    public void ResetProgress()
    {
        KillAllEnemies();
        _waveIndex = 0;
    }

    public void StopWave() => _waveActive = false;

    public void KillAllEnemies()
    {
        _waveActive = false;
        var snapshot = new List<EnemyController>(_alive);
        foreach (var e in snapshot)
            if (e != null && !e.IsDead) e.Die(false);
        _alive.Clear();
    }

  

    private void StartWave(int waveIndex)
    {
        _alive.Clear();
        _spawnedTotal = 0;
        _waveActive = true;

        _isBossWave = _bossEveryNWaves > 0 && waveIndex % _bossEveryNWaves == 0;

        int waveCount = Mathf.Max(1, _baseEnemyCount + (waveIndex - 1) * _enemyCountStep);
        int bossesDone = (waveIndex - 1) / Mathf.Max(1, _bossEveryNWaves);
        int maxPower = Mathf.Max(1, _basePower + bossesDone * _powerStep);

        if (_isBossWave)
        {
            int bossPower = Mathf.Max(1, waveCount * (1 + maxPower) / 2);

            _targetOnField = 1;
            _totalBudget = 1;
            _replacementPowerCurrent = bossPower;

            SpawnEnemy(bossPower);
        }
        else
        {
            _targetOnField = waveCount;
            _totalBudget = Mathf.Max(waveCount, waveCount + _extraRespawns);
            _replacementPowerCurrent = _replacementPower;

            for (int i = 0; i < waveCount; i++)
            {
                int power = UnityEngine.Random.Range(1, maxPower + 1);
                SpawnEnemy(power);
            }
        }

        WaveStarted?.Invoke(waveIndex, _isBossWave);
        _onWaveStarted?.Invoke(waveIndex, _isBossWave);
    }

    private EnemyController SpawnEnemy(int power)
    {
        Vector3 pos = transform.position + new Vector3(
            UnityEngine.Random.Range(_minPoint.transform.position.x, _maxPoint.transform.position.x),
            UnityEngine.Random.Range(_minPoint.transform.position.y, _maxPoint.transform.position.y),
            0);

        var enemy = Instantiate(_enemyPrefab, pos, Quaternion.identity, transform);
        enemy.Init(power);
        enemy.SetScale();
        _spawnedTotal++;
        return enemy;
    }

    private void HandleEnemyCreated(EnemyController enemy)
    {
        if (!_waveActive || enemy == null) return;
        _alive.Add(enemy);
    }

    private void HandleEnemyDied(EnemyController enemy)
    {
        if (!_waveActive || enemy == null) return;
        if (!_alive.Remove(enemy)) return;

        if (_spawnedTotal < _totalBudget && _alive.Count < _targetOnField)
            SpawnEnemy(_replacementPowerCurrent);

        if (_alive.Count == 0 && _spawnedTotal >= _totalBudget)
            FinishWave();
    }

    private void FinishWave()
    {
        _waveActive = false;
        WaveCompleted?.Invoke(_waveIndex);
        _onWaveCompleted?.Invoke(_waveIndex);
    }
}