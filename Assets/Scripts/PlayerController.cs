using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float speed = 15f;      // velocidad de avance
    public float turnSpeed = 60f;  // grados por segundo
    private float horizontalInput;
    private float forwardInput;

    void Update()
    {
        // A/D o ←/→  y  W/S o ↑/↓  (valores de -1 a 1)
        horizontalInput = Input.GetAxis("Horizontal");
        forwardInput = Input.GetAxis("Vertical");

        // Avanzar o retroceder en su propio eje Z
        transform.Translate(Vector3.forward * speed * forwardInput * Time.deltaTime);
        // Girar sobre el eje Y
        transform.Rotate(Vector3.up, turnSpeed * horizontalInput * Time.deltaTime);
    }
}
