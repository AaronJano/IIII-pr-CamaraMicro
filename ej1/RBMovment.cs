using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RBMovment : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f; // velocidad en unidades/segundo

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation; // evitar que la física haga girar el cuerpo
    }

    void FixedUpdate()
    {
        // Usar el sistema de Input antiguo (GetAxis). Esto soporta WASD, flechas y joystick según el Input Manager.
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 localMove = new Vector3(x, 0f, z);
        if (localMove.sqrMagnitude > 1f) localMove.Normalize();

        // Movimiento relativo al transform (W = forward del objeto)
        Vector3 worldMove = transform.TransformDirection(localMove) * moveSpeed;

        // Aplicar desplazamiento con MovePosition para mantener física estable
        Vector3 displacement = worldMove * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + displacement);
    }
}
