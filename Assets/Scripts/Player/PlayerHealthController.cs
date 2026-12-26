using System;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

/// <summary> Playerの体力・ダメージ・回復を管理するクラス </summary>
public class PlayerHealthController : MonoBehaviour
{
    [Header("体力設定")]
    [SerializeField, Min(1f)] private float _maxHealth = 100f;

    [Header("無敵設定")]
    [SerializeField, Min(0f)] private float _invincibilityDuration = 1f;

    [Header("持続回復設定")]
    [SerializeField, Min(0f)] private float _healthRecoveryRate = 0f;

    [Header("ダメージ設定")]
    [SerializeField, Range(0f, 1f)] private float _damageReductionRate = 0f;

    private float _currentHealth;
    private float _invincibilityTimer;      //無敵時間用(カウント用)変数
    private bool _isDead;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => _maxHealth;
    public float HealthRatio => _currentHealth / _maxHealth;
    public bool IsDead => _isDead;
    public bool IsInvincible => _invincibilityTimer > 0f;

    public event Action<float, float> OnHealthChanged;
    public event Action<float> OnDamageTaken;
    public event Action OnDeath;

    void Awake()
    {
        _currentHealth = _maxHealth;
    }

    void Update()
    {
        if (_isDead) return;

        UpdateInvincibilityTime();

        UpdateHealthRecovery();
    }

    /// <summary> 無敵時間の更新 </summary>
    private void UpdateInvincibilityTime()
    {
        if (_invincibilityTimer <= 0f) return;

        _invincibilityTimer = Math.Max(0f, _invincibilityTimer - Time.deltaTime);
    }

    ///<summary> 自然回復処理 </summary>
    private void UpdateHealthRecovery()
    {
        if (_healthRecoveryRate <= 0f) return;

        Heal(_healthRecoveryRate * Time.deltaTime);
    }

    ///<summary> 体力回復メソッド </summary>
    public void Heal(float healAmount)
    {
        if (_isDead || healAmount <= 0f) return;

        if (_currentHealth >= _maxHealth) return;

        _currentHealth = Math.Min(_maxHealth, _currentHealth + healAmount);     //過剰回復しても最大体力に調整

        NotifyHealthChanged();
    }

    ///<summary> ダメージ処理メソッド </summary>
    ///ダメージ量、無敵を無視するか、無敵を発生させるか
    public bool TakeDamage(float damage, bool ignoreInvincibility = false, bool triggerInvincibility = true, bool ignoreDamageReduction = false)
    {
        if (_isDead || damage <= 0f)
            return false;

        if (IsInvincible && !ignoreInvincibility)   //無敵&無敵を無視しないならダメージ無効
            return false;

        float reducedDamage = ignoreDamageReduction ? damage : damage * (1f - _damageReductionRate);     //ダメージ軽減処理

        if (reducedDamage <= 0f)
            return false;

        reducedDamage = Math.Max(1f, reducedDamage);        //最小ダメージを1にする(軽減後ダメージが1を下回らないように)

        float previousHealth = _currentHealth;

        _currentHealth = Math.Max(0f, _currentHealth - reducedDamage);      //ダメージを受けた後の体力が0を下回らないように

        if (_currentHealth > 0f && _currentHealth < 1f)
        {
            _currentHealth = 1f;        //生存している場合の最小体力を1にする
        }

        float actualDamage = previousHealth - _currentHealth;

        _isDead = _currentHealth <= 0f;

        if (triggerInvincibility && !_isDead)   //無敵有効ダメージ&死ななければ無敵時間開始
        {
            _invincibilityTimer = _invincibilityDuration;
        }

        NotifyHealthChanged();

        OnDamageTaken?.Invoke(actualDamage);    //ダメージ受けたよイベント発火

        if (_isDead)
        {
            OnDeath?.Invoke();
        }

        return true;
    }

    ///<summary> 最大体力を増加させる </summary>
    //最大体力の回復量と現在体力も回復させるかの設定
    public void IncreaseMaxHealth(float amount, bool increaseCurrentHealth = true)
    {
        if (_isDead || amount <= 0f) return;

        if (increaseCurrentHealth)
        {
            _currentHealth += amount * (_currentHealth / _maxHealth);
        }

        _maxHealth += amount;

        NotifyHealthChanged();
    }

    ///<summary> 自然回復量の設定 </summary>
    public void SetHealthRecoveryRate(float rate)
    {
        _healthRecoveryRate = Math.Max(0f, rate);
    }

    ///<summary> ダメージ軽減率の設定 </summary>
    public void SetDamageReductionRate(float rate)
    {
        _damageReductionRate = Mathf.Clamp01(rate);
    }

    ///<summary> ダメージ後の無敵時間を設定する </summary>
    public void SetInvincibilityDuration(float duration)
    {
        _invincibilityDuration = Mathf.Max(0f, duration);
    }

    ///<summary> 体力の変化を通知する </summary>
    private void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }
}