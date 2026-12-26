using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private PlayerHealthController _healthController;

    [SerializeField]
    private Image _healthGauge;

    [SerializeField]
    private TMP_Text _healthText;

    [Header("Color Settings")]
    [SerializeField]
    private Color _normalColor =
        new Color(1f, 1f, 1f, 0.8f);

    [SerializeField]
    private Color _lowHealthColor =
        new Color(1f, 0.3f, 0.3f, 0.85f);

    [SerializeField, Range(0f, 1f)]
    private float _lowHealthThreshold = 0.25f;

    private void OnEnable()
    {
        _healthController.OnHealthChanged
            += RefreshUI;

        RefreshUI(
            _healthController.CurrentHealth,
            _healthController.MaxHealth
        );
    }

    private void Start()
    {
        RefreshUI(
            _healthController.CurrentHealth,
            _healthController.MaxHealth
        );
    }

    private void OnDisable()
    {
        _healthController.OnHealthChanged
            -= RefreshUI;
    }

    /// <summary>
    /// 体力UIを更新する
    /// </summary>
    private void RefreshUI(float current, float max)
    {
        float ratio = max > 0f
            ? Mathf.Clamp01(current / max)
            : 0f;

        // ゲージの更新
        _healthGauge.fillAmount = ratio;

        // 数値の更新
        int currentHealth = Mathf.FloorToInt(current);
        int maxHealth = Mathf.FloorToInt(max);

        _healthText.text = $"<size=75><color=#FFFFFF>{currentHealth}</color></size>" +
            $"<space=15><size=60><color=#CCCCCC>/ {maxHealth}</color></size>";

        // ゲージの色を更新
        _healthGauge.color =
            ratio <= _lowHealthThreshold
                ? _lowHealthColor
                : _normalColor;
    }
}
