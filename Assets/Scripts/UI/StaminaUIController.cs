using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// スタミナのUIを管理するクラス
/// </summary>
public class StaminaUIController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private PlayerStaminaController _staminaController;

    [SerializeField] private Image _staminaGauge;

    [Header("ゲージの色")]
    [SerializeField] private Color _normalColor;
    [SerializeField] private Color _lowStaminaColor;

    [Header("点滅設定")]
    [SerializeField, Min(0)] private int _flashCount = 2;

    [SerializeField, Min(0.01f)] private float _flashInterval = 0.12f;

    [SerializeField, Range(0f, 1f)] private float _flashAlphaMultiplier = 0.2f;

    [Header("表示/非表示設定")]
    [SerializeField] private CanvasGroup _staminaCanvasGroup;
    [SerializeField, Min(0f)] private float _fullStaminaDisplayTime = 1f;
    [SerializeField, Min(0f)] private float _fadeOutDuration = 0.3f;

    private float _fullStaminaTimer;


    private bool _isLowStamina;
    private bool _isInitialized;

    private Coroutine _flashCoroutine;

    private void OnEnable()
    {
        _staminaController.OnStaminaChanged += HandleStaminaChanged;
    }

    private void OnDisable()
    {
        _staminaController.OnStaminaChanged -= HandleStaminaChanged;

        StopFlash();
        _isInitialized = false;
    }

    private void Start()
    {
        RefreshGauge();

        if (_staminaController.StaminaRatio == 1f)
        {
            _staminaCanvasGroup.alpha = 0f;
            _fullStaminaTimer = _fullStaminaDisplayTime;
        }
        else
        {
            _staminaCanvasGroup.alpha = 1f;
        }
    }

    private void LateUpdate()
    {
        RefreshGauge();
        UpdateVisibility();
    }

    /// <summary>
    /// スタミナの変化を受け取る
    /// </summary>
    private void HandleStaminaChanged(float current, float max)
    {
        _staminaGauge.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
    }

    /// <summary>
    /// ゲージの表示状態を更新する
    /// </summary>
    private void RefreshGauge()
    {
        float ratio = _staminaController.StaminaRatio;

        _staminaGauge.fillAmount = Mathf.Clamp01(ratio);

        bool isLow =
            ratio < _staminaController.SprintRestartThreshold
            || _staminaController.IsSprintLocked
            || ratio <= 0f;

        // 初回表示時は点滅させない
        if (!_isInitialized)
        {
            _isLowStamina = isLow;
            _isInitialized = true;

            _staminaGauge.color = GetGaugeColor();
            return;
        }

        // 境界を超えた瞬間だけ点滅
        if (_isLowStamina != isLow)
        {
            _isLowStamina = isLow;

            PlayFlash();
        }
    }

    /// <summary>
    /// 現在の状態に応じた色を取得する
    /// </summary>
    private Color GetGaugeColor()
    {
        return _isLowStamina ? _lowStaminaColor : _normalColor;
    }

    /// <summary>
    /// 点滅演出を開始する
    /// </summary>
    private void PlayFlash()
    {
        StopFlash();

        _staminaGauge.color = GetGaugeColor();

        if (_flashCount > 0)
        {
            _flashCoroutine = StartCoroutine(FlashCoroutine());
        }
    }

    /// <summary>
    /// 点滅演出を停止する
    /// </summary>
    private void StopFlash()
    {
        if (_flashCoroutine == null) return;

        StopCoroutine(_flashCoroutine);
        _flashCoroutine = null;
    }

    /// <summary>
    /// ゲージの点滅演出
    /// </summary>
    private IEnumerator FlashCoroutine()
    {
        Color baseColor = GetGaugeColor();

        Color dimColor = baseColor;
        dimColor.a *= _flashAlphaMultiplier;

        for (int i = 0; i < _flashCount; i++)
        {
            _staminaGauge.color = dimColor;

            yield return new WaitForSecondsRealtime(_flashInterval);

            _staminaGauge.color = baseColor;

            yield return new WaitForSecondsRealtime(_flashInterval);
        }

        _staminaGauge.color = baseColor;
        _flashCoroutine = null;
    }

    /// <summary>
    /// スタミナUIの表示状態を更新する
    /// </summary>
    private void UpdateVisibility()
    {
        // スタミナが満タンではない場合
        if (_staminaController.StaminaRatio < 1f)
        {
            _fullStaminaTimer = 0f;
            _staminaCanvasGroup.alpha = 1f;
            return;
        }

        // 満タンになってからの経過時間を加算
        _fullStaminaTimer += Time.deltaTime;

        // 表示維持時間中は何もしない
        if (_fullStaminaTimer < _fullStaminaDisplayTime)
        {
            return;
        }

        // フェードアウト時間が0なら即座に非表示
        if (_fadeOutDuration <= 0f)
        {
            _staminaCanvasGroup.alpha = 0f;
            return;
        }

        // 徐々にフェードアウト
        _staminaCanvasGroup.alpha = Mathf.MoveTowards(_staminaCanvasGroup.alpha, 0f, Time.deltaTime / _fadeOutDuration);
    }
}