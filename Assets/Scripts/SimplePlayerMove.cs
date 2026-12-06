using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento basico con WASD / flechas para probar al enemigo.
public class SimplePlayerMove : MonoBehaviour
{
    [SerializeField] private float speed = 5f;

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;

        Vector3 dir = Vector3.zero;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) dir.z += 1;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) dir.z -= 1;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) dir.x += 1;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) dir.x -= 1;

        transform.position += dir.normalized * speed * Time.deltaTime;
    }
}
