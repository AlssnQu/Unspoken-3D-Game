using UnityEngine;
using UnityEngine.InputSystem;

public class JugadorMovimiento : MonoBehaviour
{
    [Header("Ajustes Base")]
    public float velocidad = 5f;
    public float sensibilidad = 0.1f;
    public Transform camara;

    [Header("Salto y Gravedad")]
    public float fuerzaSalto = 1.5f;
    public float gravedad = -15f;

    [Header("Agacharse")]
    public float velocidadAgachado = 2.5f;
    public float alturaNormal = 2f;
    public float alturaAgachado = 1f;
    public float alturaCamaraNormal = 0.6f;
    public float alturaCamaraAgachado = 0.1f;

    CharacterController controlador;
    float rotacionVertical = 0f;
    Vector3 velocidadVertical;
    bool estaAgachado = false;
    public bool IsCrouched => estaAgachado;
    public bool IsSprinting { get; private set; }
    public float Stamina01 => Mathf.Clamp01(stamina / Mathf.Max(.1f, segundosEsprint));
    [Header("Esprint limitado")]
    public float multiplicadorEsprint = 1.45f;
    public float segundosEsprint = 4f;
    public float recuperacionEsprint = .8f;
    private float stamina;
    private bool exhausted;
    private Vector3 centroNormal;
    private readonly Collider[] techo = new Collider[24];

    void Start()
    {
        controlador = GetComponent<CharacterController>();
        centroNormal = controlador.center;
        stamina = Mathf.Max(.1f, segundosEsprint);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Time.timeScale <= 0) { IsSprinting = false; return; }
        float h = 0f;
        float v = 0f;

        if (Keyboard.current != null)
        {
            // WASD
            if (Keyboard.current.wKey.isPressed) v = 1f;
            if (Keyboard.current.sKey.isPressed) v = -1f;
            if (Keyboard.current.dKey.isPressed) h = 1f;
            if (Keyboard.current.aKey.isPressed) h = -1f;

            // Agacharse (Ctrl izq)
            if (Keyboard.current.leftCtrlKey.wasPressedThisFrame)
            {
                TrySetCrouched(!estaAgachado);
            }

            // Saltar (Espacio, solo en el suelo, no agachado)
            if (Keyboard.current.spaceKey.wasPressedThisFrame && controlador.isGrounded && !estaAgachado)
            {
                velocidadVertical.y = Mathf.Sqrt(fuerzaSalto * -2f * gravedad);
            }
        }

        // movimiento horizontal (cambiando de SimpleMove a Move para permitir salto)
        if (exhausted && stamina >= segundosEsprint * .35f) exhausted = false;
        IsSprinting = !estaAgachado && !exhausted && stamina > 0 && (h != 0 || v != 0)
            && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        stamina = Mathf.Clamp(stamina + (IsSprinting ? -1 : recuperacionEsprint) * Time.deltaTime, 0, Mathf.Max(.1f, segundosEsprint));
        if (stamina <= 0) exhausted = true;
        float velocidadActual = estaAgachado ? velocidadAgachado : velocidad * (IsSprinting ? multiplicadorEsprint : 1);
        Vector3 direccion = (transform.right * h) + (transform.forward * v);
        direccion = Vector3.ClampMagnitude(direccion, 1);
        controlador.Move(direccion * velocidadActual * Time.deltaTime);

        // Aplicar gravedad y salto vertical
        if (controlador.isGrounded && velocidadVertical.y < 0)
        {
            velocidadVertical.y = -2f;
        }
        velocidadVertical.y += gravedad * Time.deltaTime;
        controlador.Move(velocidadVertical * Time.deltaTime);

        // Rotación de cámara con el mouse
        if (Mouse.current != null)
        {
            float mouseX = Mouse.current.delta.x.ReadValue() * sensibilidad;
            float mouseY = Mouse.current.delta.y.ReadValue() * sensibilidad;

            transform.Rotate(0, mouseX, 0);

            rotacionVertical -= mouseY;
            rotacionVertical = Mathf.Clamp(rotacionVertical, -80f, 80f);

            camara.localRotation = Quaternion.Euler(rotacionVertical, 0, 0);
        }
    }

    public bool TrySetCrouched(bool value)
    {
        if (!controlador) controlador = GetComponent<CharacterController>();
        if (!controlador || !camara) return false;
        if (!value && estaAgachado)
        {
            Vector3 center = transform.TransformPoint(centroNormal);
            float radius = controlador.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
            float half = Mathf.Max(radius, alturaNormal * Mathf.Abs(transform.lossyScale.y) * .5f);
            int count = Physics.OverlapCapsuleNonAlloc(center + Vector3.up * (half - radius), center - Vector3.up * (half - radius),
                Mathf.Max(.05f, radius - .04f), techo, Physics.DefaultRaycastLayers & ~(1 << 31), QueryTriggerInteraction.Ignore);
            if (count == techo.Length) return false;
            for (int i = 0; i < count; i++) if (techo[i] && techo[i].transform != transform && !techo[i].transform.IsChildOf(transform)) return false;
        }
        estaAgachado = value;
        controlador.height = value ? alturaAgachado : alturaNormal;
        // Preserve the feet when crouching instead of dropping the capsule through the floor.
        controlador.center = centroNormal + Vector3.up * (controlador.height - alturaNormal) * .5f;
        Vector3 position = camara.localPosition;
        position.y = value ? alturaCamaraAgachado : alturaCamaraNormal; camara.localPosition = position;
        return true;
    }
}
