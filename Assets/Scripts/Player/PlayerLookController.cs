using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary> Playereの視点を管理するクラス </summary>
public class PlayerLookController : MonoBehaviour
{
    [Header("Look Settings")]
    [SerializeField] private CinemachineCamera _playerCamera;
    [SerializeField] private float _lookSpeed = 0.1f;

    [Header("Crouch Camera Settings")]
    [SerializeField] private float _crouchCameraHeight = 0.5f;
    [SerializeField] private float _crouchTransitionTime = 5f;　//しゃがみ完了までにかかる時間

    private PlayerMoveController _moveController;
    private float _cameraPitch = 0f;
    private float _defaultCameraHeight;
    private Coroutine _crouchCoroutine;　　//コルーチン保持

    private void Awake()
    {
        _moveController = GetComponent<PlayerMoveController>();

        if (_playerCamera != null)
        {
            _defaultCameraHeight = _playerCamera.transform.localPosition.y;
        }
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;   // カーソルを画面中央に固定
        Cursor.visible = false;                     // カーソルを非表示にする
    }

    private void OnEnable()
    {
        if (_moveController != null)
        {
            _moveController.OnCrouchStateChanged += HandleCrouchStateChanged;
        }
    }

    private void OnDisable()
    {
        if (_moveController != null)
        {
            _moveController.OnCrouchStateChanged -= HandleCrouchStateChanged;
        }
    }

    private void HandleCrouchStateChanged(bool isCrouching)
    {
        if (_crouchCoroutine != null)
        {
            StopCoroutine(_crouchCoroutine);
        }

        float targetHeight = isCrouching ? _crouchCameraHeight : _defaultCameraHeight;

        _crouchCoroutine = StartCoroutine(SmoothCrouchCoroutine(targetHeight));
    }

    /// <summary> しゃがみの補完コルーチン </summary>
    /// <returns></returns>
    private IEnumerator SmoothCrouchCoroutine(float targetHeight)
    {
        Vector3 startPos = _playerCamera.transform.localPosition;
        float startHeight = startPos.y;
        float elapsedTime = 0f;

        while (elapsedTime < _crouchTransitionTime)
        {
            elapsedTime += Time.deltaTime;
            float time = Mathf.SmoothStep(0f, 1f, elapsedTime / _crouchTransitionTime);
            Vector3 currentPos = _playerCamera.transform.localPosition;
            currentPos.y = Mathf.Lerp(startHeight, targetHeight, time);
            _playerCamera.transform.localPosition = currentPos;

            yield return null;
        }

        Vector3 finalPos = _playerCamera.transform.localPosition;
        finalPos.y = targetHeight;
        _playerCamera.transform.localPosition = finalPos;

        _crouchCoroutine = null;
    }

    /// <summary> 視点操作 </summary>
    public void OnLook(InputValue value)
    {
        Vector2 lookInput = value.Get<Vector2>();

        float mouseX = lookInput.x * _lookSpeed;
        float mouseY = lookInput.y * _lookSpeed;

        // プレイヤーを左右に回転
        transform.Rotate(Vector3.up * mouseX);

        // カメラを上下に回転
        _cameraPitch -= mouseY;
        _cameraPitch = Mathf.Clamp(_cameraPitch, -90f, 90f);

        _playerCamera.transform.localRotation =
            Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    private void Update()
    {
       
    }

    private void UpdateCameraHeight()
    {
        if (_playerCamera == null) return;

        Vector3 currentPos = _playerCamera.transform.localPosition;
        

    }
}
