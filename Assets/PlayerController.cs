using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float normalForwardSpeed = 8f;
    [SerializeField] private float boostForwardSpeed = 14f;
    [SerializeField] private float maxBoostDuration = 3f;
    [SerializeField] private float horizontalSpeed = 6f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float minX = -2.5f;
    [SerializeField] private float maxX = 2.5f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Respawn")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private float fallYLimit = -3f;

    [Header("Hit Flash")]
    [SerializeField] private Renderer modelRenderer;
    [SerializeField] private Color normalColor = new(0.22774f, 0.04734f, 0.5283f, 1f);
    [SerializeField] private Color hitColor = Color.red;
    [SerializeField] private int flashCount = 2;
    [SerializeField] private float flashInterval = 0.1f;

    [Header("Character Animation")]
    [SerializeField] private Animator characterAnimator;

    private Rigidbody rb;
    private float horizontalInput;
    private bool isGrounded;
    private bool isFinished;
    private bool isBoosting;
    private float boostTimer;

    private Material runtimeMaterial;
    private Coroutine hitFlashCoroutine;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int CelebrateHash = Animator.StringToHash("Celebrate");

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (modelRenderer != null)
        {
            runtimeMaterial = modelRenderer.material;
            runtimeMaterial.color = normalColor;
        }
    }

    private void Update()
    {
        if (isFinished)
        {
            UpdateAnimator();
            return;
        }

        ReadHorizontalInput();
        CheckGround();
        HandleJump();
        HandleBoost();
        UpdateAnimator();
        CheckFall();
    }

    private void FixedUpdate()
    {
        if (isFinished)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        float currentForwardSpeed = isBoosting ? boostForwardSpeed : normalForwardSpeed;

        Vector3 velocity = rb.linearVelocity;
        velocity.z = currentForwardSpeed;
        velocity.x = horizontalInput * horizontalSpeed;
        rb.linearVelocity = velocity;

        ClampPlayerPosition();
    }

    private void ReadHorizontalInput()
    {
        horizontalInput = 0f;

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            horizontalInput = -1f;
        }

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            horizontalInput = 1f;
        }
    }

    private void HandleJump()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && isGrounded)
        {
            Jump();
        }
    }

    private void HandleBoost()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && !isBoosting)
        {
            isBoosting = true;
            boostTimer = maxBoostDuration;
        }

        if (!isBoosting)
        {
            return;
        }

        boostTimer -= Time.deltaTime;

        if (boostTimer <= 0f)
        {
            isBoosting = false;
            boostTimer = 0f;
        }
    }

    private void Jump()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;

        if (characterAnimator != null)
        {
            characterAnimator.SetTrigger(JumpHash);
        }

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundDistance,
            groundLayer);
    }

    private void ClampPlayerPosition()
    {
        Vector3 position = rb.position;
        position.x = Mathf.Clamp(position.x, minX, maxX);
        rb.position = position;
    }

    private void CheckFall()
    {
        if (transform.position.y < fallYLimit)
        {
            Respawn();
        }
    }

    private void UpdateAnimator()
    {
        if (characterAnimator == null)
        {
            return;
        }

        float speedValue = isFinished ? 0f : (isBoosting ? 2f : 1f);

        characterAnimator.SetFloat(SpeedHash, speedValue);
        characterAnimator.SetBool(IsGroundedHash, isGrounded);
    }

    public void Respawn()
    {
        if (startPoint == null)
        {
            return;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        isBoosting = false;
        boostTimer = 0f;

        transform.position = startPoint.position;
    }

    public void Finish()
    {
        isFinished = true;
        isBoosting = false;
        boostTimer = 0f;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (characterAnimator != null)
        {
            characterAnimator.SetTrigger("Celebrate");
        }
    }

    public void Die()
    {
        isFinished = true;
        isBoosting = false;
        boostTimer = 0f;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (characterAnimator != null)
        {
            characterAnimator.SetTrigger(DieHash);
        }
    }

    public void PlayHit()
    {
        if (hitFlashCoroutine != null)
        {
            StopCoroutine(hitFlashCoroutine);
        }

        hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (runtimeMaterial == null)
        {
            yield break;
        }

        for (int i = 0; i < flashCount; i++)
        {
            runtimeMaterial.color = hitColor;
            yield return new WaitForSeconds(flashInterval);

            runtimeMaterial.color = normalColor;
            yield return new WaitForSeconds(flashInterval);
        }

        runtimeMaterial.color = normalColor;
        hitFlashCoroutine = null;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            Respawn();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }
    }
}