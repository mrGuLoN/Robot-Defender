using System;
using DG.Tweening;
using UnityEngine;

public enum CameraState
{
    None,
    StartMenu,
    OptionsMenu,
    MagazineMenu,
    Game
}

public class MenuController : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private Animator _animator;
    [SerializeField] private RuntimeAnimatorController _runtimeAnimatorController;
    [SerializeField] private PLayerController _player;

    [Header("Позиции камеры")]
    [SerializeField] private Transform _startMenuPosition;
    [SerializeField] private Transform _optionsMenuPosition;
    [SerializeField] private Transform _magazineMenuPosition;
    [SerializeField] private Transform _gamePosition;

    [Header("Анимации")]
    [SerializeField] private AnimationData[] _startMenuAnimationData;
    [SerializeField] private AnimationData[] _optionsMenuAnimationData;
    [SerializeField] private AnimationData[] _magazineMenuanimationData;
    [SerializeField] private AnimationData[] _baseAnimationData;

    [Header("Параметры камеры")]
    [SerializeField] private float _cameraMoveDuration = 1f;
    [SerializeField] private float _cameraRotateDuration = 1f;
    [SerializeField] private Ease _cameraMoveEase = Ease.InOutQuad;
    [SerializeField] private Ease _cameraRotateEase = Ease.InOutQuad;

    [Header("Опции")]
    [SerializeField] private bool _disableAnimatorDuringTransitions = true;

    [Header("Магазин")]
    [Tooltip("Корень магазина — сюда входят все Canvas/панели магазина")]
    [SerializeField] private GameObject _shopRoot;
    [SerializeField] private ShopController _shop;

    public event Action<CameraState> TransitionFinished;

    private CameraState _currentState = CameraState.None;
    private CameraState _targetState = CameraState.None;
    private Sequence _sequence;

    private void Start() => StartMenu();

    public void StartMenu()
    {
        if (_runtimeAnimatorController != null && _animator != null)
            _animator.runtimeAnimatorController = _runtimeAnimatorController;

        TransitionTo(CameraState.StartMenu, _baseAnimationData);
    }

    public void GoToStartMenu()    => TransitionTo(CameraState.StartMenu, _baseAnimationData);
    public void GoToOptionsMenu()  => TransitionTo(CameraState.OptionsMenu, _optionsMenuAnimationData);
    public void GoToMagazineMenu() => TransitionTo(CameraState.MagazineMenu, _magazineMenuanimationData);
    public void GoToGame()         => TransitionTo(CameraState.Game, null);

    private void TransitionTo(CameraState targetState, AnimationData[] targetAnims)
    {
        // МАГАЗИН СРАЗУ СКРЫТ ДО АНИМАЦИИ
        SetShopVisible(false);

        _player.SetHandGun();
        _player._isFire = false;

        if (_currentState == targetState && (_sequence == null || !_sequence.IsActive()))
        {
            SetShopVisible(targetState == CameraState.MagazineMenu);
            return;
        }

        if (_targetState == targetState && _sequence != null && _sequence.IsActive())
            return;

        if (targetState == CameraState.Game && _sequence != null && _sequence.IsActive())
        {
            _sequence.OnComplete(() => TransitionTo(targetState, targetAnims));
            return;
        }

        if (targetState != CameraState.Game)
            _animator.transform.localEulerAngles = new Vector3(0, 90, 0);

        var targetPos = GetPosition(targetState);
        if (targetPos == null)
        {
            Debug.LogError($"[MenuController] Не назначена позиция для {targetState}!", this);
            return;
        }

        KillTweens();
        _targetState = targetState;

        if (_player != null && targetState != CameraState.Game)
            _player.SetHandGun();

        if (_animator != null)
        {
            _animator.enabled = false;
            if (targetState == CameraState.Game && _runtimeAnimatorController != null)
                _animator.runtimeAnimatorController = _runtimeAnimatorController;
        }

        var seq = DOTween.Sequence();
        AppendIfNotNull(seq, BuildCameraMove(_startMenuPosition));
        AppendIfNotNull(seq, BuildBonesAnimation(_baseAnimationData));
        AppendIfNotNull(seq, BuildBonesAnimation(targetAnims));
        AppendIfNotNull(seq, BuildCameraMove(targetPos));

        seq.OnComplete(() =>
        {
            if (_sequence == seq)
                FinishTransition(targetState);
        });

        _sequence = seq;
    }

    private void SetShopVisible(bool visible)
    {
        if (_shopRoot != null)
            _shopRoot.SetActive(visible);

        if (_shop != null)
        {
            if (visible) _shop.ShowAll();
            else         _shop.HideAll();
        }
    }

    private static void AppendIfNotNull(Sequence seq, Sequence part)
    {
        if (part != null) seq.Append(part);
    }

    private Sequence BuildCameraMove(Transform target)
    {
        if (_camera == null || target == null) return null;

        var seq = DOTween.Sequence();
        bool hasAny = false;

        if (Vector3.Distance(_camera.transform.position, target.position) > 0.01f)
        {
            seq.Append(_camera.transform.DOMove(target.position, _cameraMoveDuration).SetEase(_cameraMoveEase));
            hasAny = true;
        }

        if (Quaternion.Angle(_camera.transform.rotation, target.rotation) > 1f)
        {
            var rotate = _camera.transform.DORotateQuaternion(target.rotation, _cameraRotateDuration).SetEase(_cameraRotateEase);
            if (hasAny) seq.Join(rotate);
            else seq.Append(rotate);
            hasAny = true;
        }

        return hasAny ? seq : null;
    }

    private Sequence BuildBonesAnimation(AnimationData[] anims)
    {
        if (anims == null || anims.Length == 0) return null;

        var seq = DOTween.Sequence();
        bool hasAny = false;

        foreach (var a in anims)
        {
            if (a == null || a._bone == null) continue;
            if (IsGunBone(a._bone)) continue;

            var moveTween   = a._bone.DOLocalMove(a._position, a._duration).SetEase(a._ease);
            var rotateTween = a._bone.DOLocalRotate(a._rotation, a._duration).SetEase(a._ease);

            if (!hasAny)
            {
                seq.Append(moveTween);
                seq.Join(rotateTween);
                hasAny = true;
            }
            else
            {
                seq.Join(moveTween);
                seq.Join(rotateTween);
            }
        }

        if (!hasAny)
        {
            seq.Kill();
            return null;
        }

        return seq;
    }

    private bool IsGunBone(Transform bone)
    {
        var gun = _player != null ? _player.GunTransform : null;
        if (gun == null) return false;
        return bone == gun || bone.IsChildOf(gun);
    }

    private void FinishTransition(CameraState state)
    {
        _currentState = state;
        _targetState = state;

        // ФИНАЛЬНОЕ СОСТОЯНИЕ МАГАЗИНА
        SetShopVisible(state == CameraState.MagazineMenu);

        if (_animator != null)
        {
            _animator.enabled = (state == CameraState.Game);
            if (_animator.enabled)
            {
                _player.SetFirePosition();
                _animator.transform.localEulerAngles = new Vector3(0, 0, 0);
                _player._isFire = true;
            }
            else
            {
                _player.SetHandGun();
                _animator.transform.localEulerAngles = new Vector3(0, 90, 0);
            }
        }

        TransitionFinished?.Invoke(state);
    }

    private Transform GetPosition(CameraState state) => state switch
    {
        CameraState.StartMenu => _startMenuPosition,
        CameraState.OptionsMenu => _optionsMenuPosition,
        CameraState.MagazineMenu => _magazineMenuPosition,
        CameraState.Game => _gamePosition,
        _ => null
    };

    private void KillTweens()
    {
        if (_sequence != null)
        {
            _sequence.Kill();
            _sequence = null;
        }

        if (_camera != null) _camera.transform.DOKill();

        if (_player != null && _player.GunTransform != null)
            _player.GunTransform.DOKill();

        if (_animator != null)
            foreach (var t in _animator.GetComponentsInChildren<Transform>(true))
                t.DOKill();
    }
}

[Serializable]
public class AnimationData
{
    public Transform _bone;
    public Vector3 _position;
    public Vector3 _rotation;
    public Ease _ease = Ease.OutBounce;
    public float _duration = 0.5f;
}