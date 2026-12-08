using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    public GameObject player;  // el vehículo
    public Vector3 offset = new Vector3(0, 5, -8); // arriba/atrás

    void LateUpdate()
    {
        // Detrás del vehículo, girando con él
        transform.position = player.transform.position
                           + player.transform.rotation * offset;
        // Mirar al vehículo (un poco arriba del piso)
        transform.LookAt(player.transform.position + Vector3.up * 1.5f);
    }
}
