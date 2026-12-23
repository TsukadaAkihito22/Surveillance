using System;
using TMPro.EditorUtilities;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Playerの移動を管理するクラス
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStaminaController))]
public class PlayerMoveController : MonoBehaviour
{
    private Vector3 _velocity;

    [Header("移動速度")]
    [SerializeField] private float _walkSpeed = 2f;
    [SerializeField] private float _sprintSpeed = 5f;
    [SerializeField] private float _crouchSpeed = 1f;
    [SerializeField] private float _moveSpeedMultiplier = 1f;

    [Header("しゃがみ")]
    [SerializeField] private float _crouchHeight = 1f;
    private float _defaultHeight;
    private Vector3 _defaultCenter;
    [SerializeField] private LayerMask _standCheckLayers;

    [Header("走り")]
    [SerializeField, Min(0f)] private float _sprintStopGraceTime = 0.25f;   //スタミナが少ない状態で、最後の移動から走りが解除されるまでの猶予

    [Header("参照")]
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private PlayerStaminaController _staminaController;

    private float _moveSpeed = 0f;
    private float _gravity = -9.81f;
    private float _noMoveInputTimer = 0f;

    private bool _isSprinting = false;
    private bool _isCrouching = false;
    private bool HasMoveInput => moveInput.sqrMagnitude > 0.0001f;

    public event Action<bool> OnCrouchStateChanged;

    private Vector2 moveInput;

    private void Awake()
    {
        
    }

    private void Start()
    {
        _defaultHeight = _characterController.height;
        _defaultCenter = _characterController.center;
        UpdateMoveSpeed();
    }

    private void OnEnable()
    {
        if (_staminaController != null)
        {
            _staminaController.OnStaminaDepleted += HandleStaminaDepleted;
        }
    }

    private void OnDisable()
    {
        if (_staminaController != null)
        {
            _staminaController.OnStaminaDepleted -= HandleStaminaDepleted;
        }
    }

    void Update()
    {
        if (_characterController.isGrounded && _velocity.y < 0)
        {
            _velocity.y = -2f;
        }

        // 水平移動のベクトル
        Vector3 horizontalMove = (transform.right * moveInput.x + transform.forward * moveInput.y) * _moveSpeed;

        // 重力の加算
        _velocity.y += _gravity * Time.deltaTime;

        // 水平移動と重力（Y軸）を合算して1回で動かす
        Vector3 finalMove = new Vector3(horizontalMove.x, _velocity.y, horizontalMove.z);
        _characterController.Move(finalMove * Time.deltaTime);

        UpdateSprintStopGrace();
    }

    /// <summary> 移動操作 </summary>
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();

        _staminaController.SetMoveInputState(HasMoveInput);

        // スタミナが少ない状態で立ち止まったら、ダッシュを強制解除する
        if (HasMoveInput)
        {
            _noMoveInputTimer = 0f;
        }
    }

    /// <summary> ダッシュ操作 </summary>
    public void OnSprint(InputValue value)
    {
        if (!value.isPressed) return;

        if (_isSprinting)
        {
            StopSprint();
            return;
        }

        //停止中かつスタミナが少ないときはダッシュしない
        if (!HasMoveInput && _staminaController.IsLowStamina) return;

        if (_isCrouching)
        {
            SetCrouchState(false);

            if (_isCrouching) return; //頭上チェック等で立ち上がりに失敗した場合は下記のsprint状態への移行を無視する
        }

        if (!_staminaController.TryStartSprinting()) return;

        _isSprinting = true;
        UpdateMoveSpeed();
    }

    /// <summary> しゃがみ操作 </summary>
    public void OnCrouch(InputValue value)
    {
        if (value.isPressed)
        {
            if (!_isCrouching)
            {
                StopSprint();
            }

            SetCrouchState(!_isCrouching);
        }
    }

    /// <summary> しゃがみ状態へ切り替え </summary>
    private void SetCrouchState(bool isCrouch)
    {
        if (_isCrouching == isCrouch) return;

        if (!isCrouch && !CanStandup()) //頭上チェック
        {
            return;
        }

        _isCrouching = isCrouch;

        if (_isCrouching)
        {
            _characterController.height = _crouchHeight;
            float heightDifference = _defaultHeight - _crouchHeight;
            _characterController.center = new Vector3(_defaultCenter.x, _defaultCenter.y - heightDifference / 2f, _defaultCenter.z);
        }
        else
        {
            _characterController.height = _defaultHeight;
            _characterController.center = _defaultCenter;
        }

        _staminaController.SetCrouching(_isCrouching);
        UpdateMoveSpeed();
        OnCrouchStateChanged?.Invoke(_isCrouching);
    }

    /// <summary> 頭上に立ち上がれるだけの空間があるか確認 </summary>
    private bool CanStandup()
    {
        Vector3 worldCenter = transform.TransformPoint(_defaultCenter);  //立ち上がった状態のカプセルの中心

        float halfSegment = _defaultHeight / 2f - _characterController.radius; //カプセルの上下の中心までの距離

        Vector3 point1 = worldCenter + Vector3.up * halfSegment; //カプセルの上の中心
        Vector3 point2 = worldCenter - Vector3.up * halfSegment; //カプセルの下の中心

        //立ち上がった状態のカプセルと重なるコライダーがあるか確認する
        bool hasObstacle = Physics.CheckCapsule(point1, point2, _characterController.radius, _standCheckLayers, QueryTriggerInteraction.Ignore);

        return !hasObstacle;
    }

    /// <summary> 移動入力の停止によるダッシュ状態を管理する </summary>
    private void UpdateSprintStopGrace()
    {
        if (!_isSprinting || HasMoveInput || !_staminaController.IsLowStamina)  //非ダッシュ状態or移動入力ありorスタミナが十分にある場合
        {
            _noMoveInputTimer = 0f;
            return;
        }

        _noMoveInputTimer += Time.deltaTime;

        if (_noMoveInputTimer >= _sprintStopGraceTime)  //猶予を超えたら走り状態解除
        {
            StopSprint();
        }
    }

    /// <summary> ダッシュ状態を解除する </summary>
    private void StopSprint()
    {
        _noMoveInputTimer = 0f;

        if (!_isSprinting) return;

        _isSprinting = false;
        _staminaController.StopSprinting();
        UpdateMoveSpeed();
    }

    /// <summary> 移動速度倍率の設定と適応 </summary>
    public void SetMovementSpeedMultiplier(float multiplier)
    {
        _moveSpeedMultiplier = Math.Max(0f, _moveSpeedMultiplier + multiplier);

        UpdateMoveSpeed();
    }

    /// <summary> スタミナが尽きた時の処理 </summary>
    private void HandleStaminaDepleted()
    {
        StopSprint();
    }

    /// <summary> 移動速度の更新 </summary>
    private void UpdateMoveSpeed()
    {
        if (_isCrouching)
        {
            _moveSpeed = _crouchSpeed;
        }
        else if (_isSprinting)
        {
            _moveSpeed = _sprintSpeed;
        }
        else
        {
            _moveSpeed = _walkSpeed;
        }

        _moveSpeed *= _moveSpeedMultiplier;
    }
}