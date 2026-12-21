using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Playerの移動を管理するクラス
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMoveController : MonoBehaviour
{
    private CharacterController _characterController;
    private Vector3 _velocity;

    [Header("Speed")]
    [SerializeField] private float _walkSpeed = 2f;
    [SerializeField] private float _sprintSpeed = 5f;
    [SerializeField] private float _crouchSpeed = 1f;

    [Header("Crouch")]
    [SerializeField] private float _crouchHeight = 1f;
    private float _defaultHeight;
    private Vector3 _defaultCenter;
    [SerializeField] private LayerMask _standCheckLayers;

    private float _moveSpeed = 0f;

    private float _gravity = -9.81f;

    private bool _isSprinting = false;
    private bool _isCrouching = false;

    public event Action<bool> OnCrouchStateChanged;

    private Vector2 moveInput;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
    }

    private void Start()
    {
        _moveSpeed = _walkSpeed;
        _defaultHeight = _characterController.height;
        _defaultCenter = _characterController.center;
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
    }

    /// <summary> 移動操作 </summary>
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    /// <summary> ダッシュ操作 </summary>
    public void OnSprint(InputValue value)
    {
        if (!value.isPressed) return;

        if (_isCrouching)
        {
            SetCrouchState(false);

            if (_isCrouching) return; //頭上チェック等で立ち上がりに失敗した場合は下記のsprint状態への移行を無視する
        }

        _isSprinting = !_isSprinting;
        _moveSpeed = _isSprinting ? _sprintSpeed : _walkSpeed;
    }

    /// <summary> しゃがみ操作 </summary>
    public void OnCrouch(InputValue value)
    {
        if (value.isPressed)
        {
            if (!_isCrouching)
            {
                _isSprinting = false;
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
            _moveSpeed = _crouchSpeed;
            _characterController.height = _crouchHeight;
            float heightDifference = _defaultHeight - _crouchHeight;
            _characterController.center = new Vector3(_defaultCenter.x, _defaultCenter.y - heightDifference / 2f, _defaultCenter.z);
        }
        else
        {
            _moveSpeed = _walkSpeed;
            _characterController.height = _defaultHeight;
            _characterController.center = _defaultCenter;
        }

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
}