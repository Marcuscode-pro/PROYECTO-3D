using UnityEngine;

// Se agrega a cada roca que cae: quita el aviso al tocar algo y cuenta los golpes al Player.
public class FallingRock : MonoBehaviour
{
    public RockFallZone zone;
    public GameObject marker;
    bool landed;
    bool hitPlayer;

    void OnCollisionEnter(Collision collision)
    {
        if (!hitPlayer && collision.rigidbody != null
            && collision.rigidbody.GetComponent<PlayerController>() != null)
        {
            hitPlayer = true;
            RockFallZone.hits++;
        }
        if (!landed)
        {
            landed = true;
            if (marker != null) Destroy(marker);
        }
    }

    void OnDestroy()
    {
        if (marker != null) Destroy(marker);
        if (zone != null) zone.RockDestroyed();
    }
}
