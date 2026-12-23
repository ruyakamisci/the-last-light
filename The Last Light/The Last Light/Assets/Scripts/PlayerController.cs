using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public float speed = 5f;
    public float mouseSensitivity = 0.15f;
    public Transform playerCamera;

    private Rigidbody rb;

    private Vector2 movementInput;

    private float xRotation;
    private float yRotation;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Oyuncunun devrilmesini engelle.
        // Y eksenindeki yatay dönüþe izin ver.
        rb.constraints =
            (rb.constraints & ~RigidbodyConstraints.FreezeRotationY)
            | RigidbodyConstraints.FreezeRotationX
            | RigidbodyConstraints.FreezeRotationZ;
    }

    void OnEnable()
    {
        rb.constraints &= ~RigidbodyConstraints.FreezeRotationY;

        yRotation = transform.eulerAngles.y;

        if (playerCamera != null)
        {
            xRotation = Mathf.DeltaAngle(
                0f,
                playerCamera.localEulerAngles.x
            );
        }

        movementInput = Vector2.zero;
    }

    // Kontrol kapaliyken (kurt saldirisi, diyalog) carpma ve surtunme
    // govdeyi donduremesin; bakis yonu oldugu gibi kalir.
    void OnDisable()
    {
        if (rb == null)
            return;

        rb.angularVelocity = Vector3.zero;
        rb.constraints |= RigidbodyConstraints.FreezeRotationY;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed)
                vertical += 1f;

            if (Keyboard.current.sKey.isPressed)
                vertical -= 1f;

            if (Keyboard.current.dKey.isPressed)
                horizontal += 1f;

            if (Keyboard.current.aKey.isPressed)
                horizontal -= 1f;
        }

        movementInput = new Vector2(
            horizontal, vertical
        ).normalized;

        if (Mouse.current != null)
        {
            Vector2 mouseDelta =
                Mouse.current.delta.ReadValue();

            yRotation +=
                mouseDelta.x * mouseSensitivity;

            xRotation -=
                mouseDelta.y * mouseSensitivity;

            xRotation = Mathf.Clamp(
                xRotation, -85f, 85f
            );
        }

        if (playerCamera != null)
        {
            playerCamera.localRotation =
                Quaternion.Euler(xRotation, 0f, 0f);
        }
    }

    void FixedUpdate()
    {
        Quaternion targetRotation =
            Quaternion.Euler(0f, yRotation, 0f);

        rb.angularVelocity = Vector3.zero;

        rb.MoveRotation(targetRotation);

        Vector3 movement =
            targetRotation * new Vector3(
                movementInput.x,
                0f,
                movementInput.y
            );

        rb.linearVelocity = new Vector3(
            movement.x * speed,
            rb.linearVelocity.y,
            movement.z * speed
        );
    }
}