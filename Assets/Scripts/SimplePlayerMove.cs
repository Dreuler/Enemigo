using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento del jugador con WASD / flechas.
// Se mueve segun hacia donde mira la camara (funciona con la camara Cinemachine)
// y gira hacia la direccion en la que camina.
public class SimplePlayerMove : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float velocidadGiro = 12f;
    [Tooltip("Si se deja vacio usa la Main Camera.")]
    [SerializeField] private Transform camara;

    void Start()
    {
        if (camara == null && Camera.main != null) camara = Camera.main.transform;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;

        Vector2 entrada = Vector2.zero;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) entrada.y += 1;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) entrada.y -= 1;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) entrada.x += 1;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) entrada.x -= 1;

        Vector3 dir = DireccionRelativaCamara(entrada);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        transform.position += dir * speed * Time.deltaTime;

        // Girar hacia donde camina
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, velocidadGiro * Time.deltaTime);
        }
    }

    private Vector3 DireccionRelativaCamara(Vector2 entrada)
    {
        // Si la camara es hija del jugador no se usa (giraria con el), se usan los ejes del mundo
        if (camara == null || camara.IsChildOf(transform))
            return new Vector3(entrada.x, 0f, entrada.y);

        Vector3 adelante = camara.forward; adelante.y = 0f; adelante.Normalize();
        Vector3 derecha = camara.right; derecha.y = 0f; derecha.Normalize();
        return adelante * entrada.y + derecha * entrada.x;
    }
}
