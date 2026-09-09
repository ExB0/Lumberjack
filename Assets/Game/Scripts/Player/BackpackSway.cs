using UnityEngine;

public class BackpackSway : MonoBehaviour
{
    [Header("Sway")]
    [SerializeField] private float _maxAngle = 8f;
    [SerializeField] private float _swaySpeed = 8f;
    [SerializeField] private float _smooth = 8f;

    [Header("Movement")]
    [SerializeField] private float _minMovementSpeed = 0.1f;
    [SerializeField] private float _maxMovementSpeed = 4f;

    [Header("Position")]
    [SerializeField] private float _sideOffset = 0.03f;

    private Vector3 _startLocalPosition;
    private Quaternion _startLocalRotation;

    private Transform _player;

    private float _swayTime;
    private float _currentAngle;
    private float _currentOffset;

    private void Awake()
    {
        _startLocalPosition = transform.localPosition;
        _startLocalRotation = transform.localRotation;

        _player = transform.root;
    }

    private void Update()
    {
        if (_player == null)
            return;

        UpdateSway();
    }

    private void UpdateSway()
    {
        Vector3 velocity = GetPlayerVelocity();

        float movementAmount = CalculateMovementAmount(velocity);

        if (movementAmount > 0.01f)
            UpdateMovingSway(movementAmount);
        else
            ResetSway();

        ApplySway();
    }

    private float CalculateMovementAmount(Vector3 velocity)
    {
        float speed = velocity.magnitude;

        return Mathf.InverseLerp(_minMovementSpeed, _maxMovementSpeed, speed);
    }

    private void UpdateMovingSway(float movementAmount)
    {
        UpdateSwayTime();

        float wave = CalculateWave();

        float targetAngle = CalculateTargetAngle(wave, movementAmount);

        float targetOffset = CalculateTargetOffset(wave, movementAmount);

        SmoothSway(targetAngle, targetOffset);
    }

    private void UpdateSwayTime()
    {
        _swayTime += Time.deltaTime * _swaySpeed;
    }

    private float CalculateWave()
    {
        return Mathf.Sin(_swayTime);
    }

    private float CalculateTargetAngle(float wave, float movementAmount)
    {
        return wave * _maxAngle * movementAmount;
    }

    private float CalculateTargetOffset(float wave, float movementAmount)
    {
        return wave * _sideOffset * movementAmount;
    }

    private void SmoothSway(float targetAngle, float targetOffset)
    {
        float smoothFactor = CalculateSmoothFactor();

        _currentAngle = Mathf.Lerp(_currentAngle, targetAngle, smoothFactor);

        _currentOffset = Mathf.Lerp(_currentOffset, targetOffset, smoothFactor);
    }

    private void ResetSway()
    {
        float smoothFactor = CalculateSmoothFactor();

        _currentAngle = Mathf.Lerp(_currentAngle, 0f, smoothFactor);

        _currentOffset = Mathf.Lerp(_currentOffset, 0f, smoothFactor);
    }

    private float CalculateSmoothFactor()
    {
        return 1f - Mathf.Exp(-_smooth * Time.deltaTime);
    }

    private void ApplySway()
    {
        Vector3 position = CalculateSwayPosition();
        Quaternion rotation = CalculateSwayRotation();

        transform.SetLocalPositionAndRotation(position, rotation);
    }

    private Vector3 CalculateSwayPosition()
    {
        Vector3 position = _startLocalPosition;

        position.x += _currentOffset;

        return position;
    }

    private Quaternion CalculateSwayRotation()
    {
        return _startLocalRotation *
               Quaternion.Euler(0f, 0f, _currentAngle);
    }

    private Vector3 GetPlayerVelocity()
    {

        if (_player.TryGetComponent<CharacterController>(out var controller))
            return controller.velocity;


        if (_player.TryGetComponent<Rigidbody>(out var rb))
            return rb.velocity;

        return Vector3.zero;
    }
}