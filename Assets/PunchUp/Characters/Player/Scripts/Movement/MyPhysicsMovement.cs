using UnityEngine;
using UnityEngine.InputSystem;

public class MyPhysicsMovement : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;

    [SerializeField] private float _speed = 8.0f;
    [SerializeField] private float _control = 30.0f;
    
    [SerializeField] private float _timeScaleGoal = 0.3f;

    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _groundCheckDistance = 2.0f;
    [SerializeField] private Transform _groundCheckOrigin;
    [SerializeField] private float _groundCheckRadius = 1.0f;
    private Vector3 _groundNormal;
    private bool _isGrounded = false;
    private float _distanceToGround = 0.0f;

    [SerializeField] private float _gravity;
    [SerializeField] private float _jumpForce = 8.0f;
    private bool _canSnap = true;

    private bool _hasMoveInput;
    private Vector3 _moveInput;
    private Vector3 _localMoveInput;
    private Vector3 _moveInput2D;
    private Vector3 _startPosition;
    // the 2 would be an arbitrary offset
    private Vector3 _snapAmount => -transform.up * (_distanceToGround - 2);

    private void OnValidate()
    {
        if(_rb == null ) _rb = GetComponent<Rigidbody>();
    }

    public void OnMove(InputValue inputValue)
    {
        _moveInput2D = inputValue.Get<Vector2>();
    }

    public void OnJump()
    {
        //_rb.linearVelocity = new Vector3(_rb.linearVelocity.x, _rb.linearVelocity.y + Mathf.Sqrt(-2f * -_gravity * _jumpForce), _rb.linearVelocity.z);
        _rb.linearVelocity = transform.up * _jumpForce;
        _canSnap = false;
    }

    private void SetMoveInput(Vector3 input)
    {
        input = Vector3.ClampMagnitude(input, 1f);
        _hasMoveInput = input.magnitude > 0.1f;
        input = _hasMoveInput ? input : Vector3.zero;
        // remove y component of movement but retain overall magnitude
        Vector3 flattened = new Vector3(input.x, 0f, input.z);
        flattened = flattened.normalized * input.magnitude;
        _moveInput = flattened;

        // moves world input to local
        _localMoveInput = transform.InverseTransformDirection(_moveInput);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _startPosition = transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        // map 2D input to 3D space before moving character
        Vector3 right = Camera.main.transform.right; // thumb
        Vector3 up = Vector3.up;                     // pointer finger
        Vector3 forward = Vector3.Cross(right, up);  // middle finger
        Vector3 moveInput3D = forward * _moveInput2D.y + right * _moveInput2D.x;
        SetMoveInput(moveInput3D);

        if (Input.GetKeyDown(KeyCode.F))
        {
            if(Time.timeScale != 1.0f)
            {
                Time.timeScale = 1.0f;
            }
            else
            {
                Time.timeScale = _timeScaleGoal;
            }
        }
        if (Input.GetKeyDown(KeyCode.T))
        {
            Teleport(_startPosition);
        }
    }

    private void FixedUpdate()
    {
        bool wasGroundedLastFrame = _isGrounded;
        _isGrounded = GroundCheck();
        // landed
        if(wasGroundedLastFrame && !_isGrounded) _canSnap = true;
        Movement();
    }

    private bool GroundCheck()
    {
        _groundNormal = Vector3.up;

        //if (Physics.Raycast(_groundCheckOrigin.position, -transform.up, out RaycastHit hitInfo, _groundCheckDistance, _groundLayer, QueryTriggerInteraction.Ignore))
        //{
        //    _groundNormal = hitInfo.normal;
        //    _distanceToGround = hitInfo.distance;
        //    return true;
        //}
        //else
        //{
        //    return false;
        //}


        RaycastHit[] hits = new RaycastHit[10];

        int numberOfHits = Physics.SphereCastNonAlloc(_groundCheckOrigin.position, _groundCheckRadius, -transform.up, hits, _groundCheckDistance, _groundLayer, QueryTriggerInteraction.UseGlobal);

        if(numberOfHits == 0)
        {
            Debug.Log("Hit nothing");
            return false;
        }
        else
        {
            float currentDistance = 0;
            float previousClosest = Mathf.Infinity;
            RaycastHit closestHit = hits[0];

            for (int i = 0; i < numberOfHits; i++)
            {
                currentDistance = hits[i].distance;

                if(currentDistance < previousClosest)
                {
                    previousClosest = currentDistance;
                    closestHit = hits[i];
                }

                _groundNormal = closestHit.normal;
                _distanceToGround = closestHit.distance;
                Debug.Log(_groundNormal);
            }

            return true;
        }
    }

    private void Movement()
    {
        Vector3 verticalVelocity = Vector3.Project(_rb.linearVelocity, _groundNormal);

        Vector3 input = _moveInput;
        Vector3 right = Vector3.Cross(transform.up, input);
        Vector3 forward = Vector3.Cross(right, _groundNormal);

        Vector3 targetVelocity = forward * _speed;

        Vector3 velocityDiff = targetVelocity - _rb.linearVelocity;
        // vertical velocity affecting gravity
        // setting to 0 fixes gravity why?
        // we need to turn you velocity in reference to the ground normal to 0
        Debug.Log(verticalVelocity);

        Vector3 controlledVel = velocityDiff * _control;
        if (_isGrounded && _canSnap)
        {
            // basically make velocityDiff.the direction the ground normal is to 0, dunno if this is doing that
            controlledVel -= verticalVelocity;
        }
        else
        {
            controlledVel.y = 0;
            //controlledVel -= verticalVelocity;
        }

        controlledVel -= _groundNormal * _gravity;
        _rb.AddForce(controlledVel);
    }

    private void Teleport(Vector3 position)
    {
        _rb.position = position;
        transform.position = position;
        _rb.linearVelocity = Vector3.zero;
    }
}
