using DG.Tweening;
using UnityEngine;

public class PLayerController : MonoBehaviour
{
    private static readonly int Walked = Animator.StringToHash("Walked");
    [SerializeField] private Animator _animator;
    [SerializeField] private Joystick _joystick;
    [SerializeField] private Transform _player;
    [SerializeField] private float _speed = 10f;
    [SerializeField] private Transform _gunTransform;
    [SerializeField] private Transform _handGunPosition;
    [SerializeField] private PlayerShooter _playerShooter;
    [SerializeField] private float _fireInSec;
    public bool _isFire;
    private float _currentTimer;
    private float _fireDelay;
    private Transform _currentGunTransform;

    public Transform GunTransform => _gunTransform;
    public float FireRate => _fireInSec;

    private void Awake()
    {
        _currentGunTransform = new GameObject("CurrentGun").transform;
        _currentGunTransform.parent = _gunTransform.parent;
        _currentGunTransform.position = _gunTransform.position;
        _currentGunTransform.rotation = _gunTransform.rotation;
        _fireDelay = _fireInSec > 0.0001f ? 1f / _fireInSec : 0f;
        _currentTimer = _fireDelay;
        SetHandGun();
    }

    public void SetHandGun()
    {
        _gunTransform.SetParent(_handGunPosition);
        _gunTransform.localPosition = Vector3.zero;
        _gunTransform.localRotation = Quaternion.identity;
        _gunTransform.localScale = Vector3.one;
    }

    public void SetFirePosition()
    {
        _gunTransform.SetParent(_currentGunTransform);
        _gunTransform.localPosition = Vector3.zero;
        _gunTransform.localRotation = Quaternion.identity;
        _gunTransform.localScale = Vector3.one;
    }

    public void SetFireRate(float shotsPerSecond)
    {
        _fireInSec = Mathf.Max(0.01f, shotsPerSecond);
        _fireDelay = 1f / _fireInSec;
        if (_currentTimer > _fireDelay)
            _currentTimer = _fireDelay;
    }

    private void Update()
    {
        _animator.SetFloat(Walked, -1 * _joystick.Horizontal);
        _player.position += new Vector3(_joystick.Horizontal * _speed * Time.deltaTime, 0, 0);

        _currentTimer -= Time.deltaTime;
        if (_currentTimer <= 0 && _isFire)
        {
            if (_playerShooter != null)
                _playerShooter.Shoot();
            _gunTransform.localPosition = Vector3.zero;
            _gunTransform.localRotation = Quaternion.identity;
            _gunTransform.DOLocalMoveZ(-0.1f, 0.1f).SetLoops(2, LoopType.Yoyo);
            _currentTimer = _fireDelay > 0f ? _fireDelay : Time.deltaTime;
        }
    }
}