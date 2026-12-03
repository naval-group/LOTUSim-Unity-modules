//===========================================================================//
//                       FreeFlyCamera (Version 1.2)                         //
//                        (c) 2019 Sergey Stafeyev                           //
//===========================================================================//

using UnityEngine;

public class FreeFlyCamera : MonoBehaviour
{
    /// <summary>Which local axis of this object counts as "forward" for movement and mouse look.</summary>
    public enum ForwardAxis
    {
        PositiveZ = 0,
        PositiveX = 1,
        NegativeZ = 2,
        NegativeX = 3,
    }

    #region UI

    [Space]

    [SerializeField]
    [Tooltip("The script is currently active")]
    private bool _active = true;

    [SerializeField]
    [Tooltip("Local axis of this object treated as forward (W/S, scroll, mouse look). Unity cameras use +Z.")]
    private ForwardAxis _forwardAxis = ForwardAxis.PositiveZ;

    [Space]

    [SerializeField]
    [Tooltip("Camera rotation by mouse movement is active")]
    private bool _enableRotation = true;

    [SerializeField]
    [Tooltip("Sensitivity of mouse rotation")]
    private float _mouseSense = 1.8f;

    [SerializeField]
    [Tooltip("Invert vertical mouse look (mouse up = look down)")]
    private bool _invertY = false;

    [SerializeField]
    [Tooltip("Invert horizontal mouse look (mouse right = turn left)")]
    private bool _invertX = false;

    [SerializeField]
    [Range(0f, 89.9f)]
    [Tooltip("Maximum up/down tilt in degrees. Prevents the view flipping over the top")]
    private float _maxPitch = 89f;

    [Space]

    [SerializeField]
    [Tooltip("Camera zooming in/out by 'Mouse Scroll Wheel' is active")]
    private bool _enableTranslation = true;

    [SerializeField]
    [Tooltip("Velocity of camera zooming in/out")]
    private float _translationSpeed = 55f;

    [Space]

    [SerializeField]
    [Tooltip("Camera movement by 'W','A','S','D','Q','E' keys is active")]
    private bool _enableMovement = true;

    [SerializeField]
    [Tooltip("Camera movement speed")]
    private float _movementSpeed = 10f;

    [SerializeField]
    [Tooltip("Speed of the quick camera movement when holding the 'Left Shift' key")]
    private float _boostedSpeed = 50f;

    [SerializeField]
    [Tooltip("Boost speed")]
    private KeyCode _boostSpeed = KeyCode.LeftShift;

    [SerializeField]
    [Tooltip("Move up")]
    private KeyCode _moveUp = KeyCode.E;

    [SerializeField]
    [Tooltip("Move down")]
    private KeyCode _moveDown = KeyCode.Q;

    [Space]

    [SerializeField]
    [Tooltip("Acceleration at camera movement is active")]
    private bool _enableSpeedAcceleration = true;

    [SerializeField]
    [Tooltip("Rate which is applied during camera movement")]
    private float _speedAccelerationFactor = 1.5f;

    [Space]

    [SerializeField]
    [Tooltip("This keypress will move the camera to initialization position")]
    private KeyCode _initPositonButton = KeyCode.R;

    #endregion UI

    private CursorLockMode _wantedMode;

    private float _currentIncrease = 1;
    private float _currentIncreaseMem = 0;

    private Vector3 _initPosition;
    private Vector3 _initRotation;

    // Accumulated look angles (degrees). Tracked explicitly instead of read back from
    // transform.eulerAngles, which wraps to 0..360 and makes pitch flip past vertical.
    private float _yaw;
    private float _pitch;
    private float _roll;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_boostedSpeed < _movementSpeed)
            _boostedSpeed = _movementSpeed;
    }
#endif


    private void Start()
    {
        _initPosition = transform.position;
        _initRotation = transform.eulerAngles;
        SyncAnglesFromTransform();
    }

    // Rotation (about local Y) that maps Unity's +Z onto the chosen forward axis.
    private Quaternion AxisOffset
    {
        get
        {
            switch (_forwardAxis)
            {
                case ForwardAxis.PositiveX: return Quaternion.Euler(0f, 90f, 0f);
                case ForwardAxis.NegativeZ: return Quaternion.Euler(0f, 180f, 0f);
                case ForwardAxis.NegativeX: return Quaternion.Euler(0f, -90f, 0f);
                default: return Quaternion.identity;
            }
        }
    }

    // Orientation of the "virtual" view: this object's rotation re-based so the chosen axis is +Z.
    private Quaternion ViewRotation => transform.rotation * AxisOffset;

    private Vector3 ViewForward => ViewRotation * Vector3.forward;
    private Vector3 ViewRight => ViewRotation * Vector3.right;
    private Vector3 ViewUp => ViewRotation * Vector3.up;

    private void SyncAnglesFromTransform()
    {
        Vector3 e = ViewRotation.eulerAngles;
        _yaw = e.y;
        _pitch = Mathf.DeltaAngle(0f, e.x); // 0..360 -> -180..180
        _roll = e.z;
    }

    private void OnEnable()
    {
        if (_active)
            _wantedMode = CursorLockMode.Locked;

        // Another script (e.g. CameraModeSwitcher follow mode) may have moved us while disabled.
        SyncAnglesFromTransform();
    }

    // Apply requested cursor state
    private void SetCursorState()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = _wantedMode = CursorLockMode.None;
        }

        if (Input.GetMouseButtonDown(0))
        {
            _wantedMode = CursorLockMode.Locked;
        }

        // Apply cursor state
        Cursor.lockState = _wantedMode;
        // Hide cursor when locking
        Cursor.visible = (CursorLockMode.Locked != _wantedMode);
    }

    private void CalculateCurrentIncrease(bool moving)
    {
        _currentIncrease = Time.deltaTime;

        if (!_enableSpeedAcceleration || _enableSpeedAcceleration && !moving)
        {
            _currentIncreaseMem = 0;
            return;
        }

        _currentIncreaseMem += Time.deltaTime * (_speedAccelerationFactor - 1);
        _currentIncrease = Time.deltaTime + Mathf.Pow(_currentIncreaseMem, 3) * Time.deltaTime;
    }

    private void Update()
    {
        if (!_active)
            return;

        SetCursorState();

        if (Cursor.visible)
            return;

        // Translation
        if (_enableTranslation)
        {
            transform.position += ViewForward * Input.mouseScrollDelta.y * Time.deltaTime * _translationSpeed;
        }

        // Movement
        if (_enableMovement)
        {
            Vector3 deltaPosition = Vector3.zero;
            float currentSpeed = _movementSpeed;

            if (Input.GetKey(_boostSpeed))
                currentSpeed = _boostedSpeed;

            Vector3 forward = ViewForward, right = ViewRight, up = ViewUp;

            if (Input.GetKey(KeyCode.W))
                deltaPosition += forward;

            if (Input.GetKey(KeyCode.S))
                deltaPosition -= forward;

            if (Input.GetKey(KeyCode.A))
                deltaPosition -= right;

            if (Input.GetKey(KeyCode.D))
                deltaPosition += right;

            if (Input.GetKey(_moveUp))
                deltaPosition += up;

            if (Input.GetKey(_moveDown))
                deltaPosition -= up;

            // Calc acceleration
            CalculateCurrentIncrease(deltaPosition != Vector3.zero);

            transform.position += deltaPosition * currentSpeed * _currentIncrease;
        }

        // Rotation
        if (_enableRotation)
        {
            float mouseX = Input.GetAxis("Mouse X") * _mouseSense * (_invertX ? -1f : 1f);
            float mouseY = Input.GetAxis("Mouse Y") * _mouseSense * (_invertY ? -1f : 1f);

            // Yaw around world up, pitch around the object's own right axis.
            // Mouse up => look up (negative X rotation in Unity).
            _yaw += mouseX;
            _pitch = Mathf.Clamp(_pitch - mouseY, -_maxPitch, _maxPitch);

            // Build the view rotation, then undo the axis offset to get this object's rotation.
            transform.rotation = Quaternion.Euler(_pitch, _yaw, _roll) * Quaternion.Inverse(AxisOffset);
        }

        // Return to init position
        if (Input.GetKeyDown(_initPositonButton))
        {
            transform.position = _initPosition;
            transform.eulerAngles = _initRotation;
            SyncAnglesFromTransform();
        }
    }
}
