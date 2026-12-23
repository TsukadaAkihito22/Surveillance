
using System;
using UnityEngine;

/// <summary>
/// Playerのスタミナを管理するクラス
/// </summary>
public class PlayerStaminaController : MonoBehaviour
{
    [Header("Stamina")]
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _drainRate = 20f;
    [SerializeField] private float _recoveryRate = 10f;

    [Header("Sprint Restriction")]
    [Range(0f, 1f)]
    [SerializeField] private float _sprintRestartThreshold = 0.2f;

    [Header("Crouch Recovery")]
    [SerializeField] private float _crouchRecoveryMultiplier = 1f;

    private float _currentStamina;
    private bool _isSprinting;
    private bool _isCrouching;
    private bool _isSprintLocked;
    private bool _staminaConsumptionEnabled = true;

    public float CurrentStamina => _currentStamina;
    public float MaxStamina => _maxStamina;

    public bool IsSprintLocked => _isSprintLocked;

    public event Action<float, float> OnStaminaChanged;
    public event Action OnStaminaDepleted;

    private void Awake()
    {
        _currentStamina = _maxStamina;
    }

    private void Update()
    {
        if (_isSprinting)
        {
            UpdateStaminaConsumption(); //走ってたら消費
        }
        else
        {
            UpdateStaminaRecovery();　　//走ってなかったら回復
        }

        UpdateSprintLock();

        Debug.Log(_currentStamina);
    }

    /// <summary>
    /// ダッシュを開始できるか確認する
    /// </summary>
    public bool TryStartSprinting()
    {
        if (_isSprinting || _isSprintLocked)
        {
            return false;
        }

        float threshold = _maxStamina * _sprintRestartThreshold;

        if (_currentStamina < threshold || _currentStamina <= 0f)
        {
            _isSprintLocked = true;
            return false;
        }

        _isSprinting = true;
        return true;
    }

    /// <summary>
    /// ダッシュを終了する
    /// </summary>
    public void StopSprinting()
    {
        if (!_isSprinting) return;

        _isSprinting = false;

        float threshold = _maxStamina * _sprintRestartThreshold;

        if (_currentStamina <= threshold)
        {
            _isSprintLocked = true;
        }
    }

    /// <summary>
    /// スタミナを消費する
    /// </summary>
    private void UpdateStaminaConsumption()
    {
        if (!_staminaConsumptionEnabled) return;

        _currentStamina -= _drainRate * Time.deltaTime;

        if (_currentStamina <= 0f)
        {
            _currentStamina = 0f;
            _isSprinting = false;
            _isSprintLocked = true;

            OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
            OnStaminaDepleted?.Invoke();

            return;
        }

        OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
    }

    /// <summary>
    /// スタミナを回復する
    /// </summary>
    private void UpdateStaminaRecovery()
    {
        float recoveryMultiplier = _isCrouching ? _crouchRecoveryMultiplier : 1f;

        _currentStamina += _recoveryRate * recoveryMultiplier * Time.deltaTime;

        _currentStamina = Mathf.Min(_currentStamina, _maxStamina);

        OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
    }

    /// <summary>
    /// 再ダッシュ可能になるか確認する
    /// </summary>
    private void UpdateSprintLock()
    {
        if (!_isSprintLocked) return;

        float threshold = _maxStamina * _sprintRestartThreshold;

        if (_currentStamina >= threshold)
        {
            _isSprintLocked = false;
        }
    }

    public void SetCrouching(bool isCrouching)
    {
        _isCrouching = isCrouching;
    }

    /// <summary>
    /// スタミナ消費の有効・無効を切り替える
    /// </summary>
    public void SetStaminaConsumptionEnabled(bool enabled)
    {
        _staminaConsumptionEnabled = enabled;
    }

    /// <summary>
    /// 最大スタミナを増加させる
    /// </summary>
    public void IncreaseMaxStamina(float amount)
    {
        if (amount <= 0f) return;

        _maxStamina += amount;

        OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
    }

    /// <summary>
    /// スタミナ回復量の倍率を変更する
    /// </summary>
    public void SetCrouchRecoveryMultiplier(float multiplier)
    {
        _crouchRecoveryMultiplier = Mathf.Max(0f, multiplier);
    }
}