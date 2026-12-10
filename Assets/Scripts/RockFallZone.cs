using UnityEngine;


[RequireComponent(typeof(BoxCollider))]
public class RockFallZone : MonoBehaviour
{
    public RoadBuilder road;             // para que las rocas caigan sobre la carretera
    public GameObject rockPrefab;        // SM_Rock_Boulder_01
    public Material markerMaterial;      // material del círculo de aviso (opcional)

    [Header("Ritmo")]
    public float spawnInterval = 0.7f;   // segundos entre rocas
    public int maxRocks = 25;            // rocas vivas a la vez como máximo

    [Header("Caída")]
    public float spawnHeight = 30f;      // altura desde la que caen
    public float aheadMin = 15f;         // distancia mínima delante del Player
    public float aheadMax = 45f;         // distancia máxima delante del Player
    [Range(0f, 1f)]
    public float aimAtPlayerChance = 0.35f; // probabilidad de apuntar a donde estará el Player

    [Header("Rocas")]
    public float rockScaleMin = 0.8f;
    public float rockScaleMax = 2f;
    public float rockMass = 300f;
    public float rockLifeTime = 10f;

    public static int hits;              // golpes de roca recibidos (para el aviso en pantalla)

    BoxCollider box;
    Transform playerRef;   // el Player de la escena
    Transform player;      // distinto de null solo mientras está dentro de la zona
    Vector3 lastPlayerPos;
    Vector3 playerVelocity;
    float timer;
    int aliveRocks;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Start()
    {
        hits = 0;
        box = GetComponent<BoxCollider>();
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) playerRef = pc.transform;
    }

    void Update()
    {
        // ¿El Player está dentro de la zona?
        bool inside = playerRef != null && box.bounds.Contains(playerRef.position);
        if (inside && player == null)
        {
            player = playerRef;
            lastPlayerPos = player.position;
            playerVelocity = Vector3.zero;
            timer = 0.3f; // primera roca casi de inmediato
        }
        else if (!inside)
        {
            player = null;
        }
        if (player == null || rockPrefab == null) return;

        // Velocidad del Player calculada a partir de su movimiento (usa Translate, no velocity)
        if (Time.deltaTime > 0f)
        {
            Vector3 v = (player.position - lastPlayerPos) / Time.deltaTime;
            playerVelocity = Vector3.Lerp(playerVelocity, v, 0.2f);
        }
        lastPlayerPos = player.position;

        timer -= Time.deltaTime;
        if (timer <= 0f && aliveRocks < maxRocks)
        {
            timer = spawnInterval;
            SpawnRock();
        }
    }

    void SpawnRock()
    {
        float fallTime = Mathf.Sqrt(2f * spawnHeight / Mathf.Abs(Physics.gravity.y));
        Vector3 ground;

        if (Random.value < aimAtPlayerChance && playerVelocity.sqrMagnitude > 4f)
        {
            // Cae justo donde estará el Player si sigue igual: hay que reaccionar
            ground = player.position + playerVelocity * fallTime;
        }
        else if (road != null)
        {
            // Delante del Player medido sobre esta recta (sirve aunque la recta esté girada)
            float playerZ = road.transform.InverseTransformPoint(player.position).z;
            float z = Mathf.Min(playerZ + Random.Range(aheadMin, aheadMax), road.EndZ - road.width * 0.5f);
            float lateral = Random.Range(-road.width * 0.5f + 2f, road.width * 0.5f - 2f);
            ground = road.PointAt(z, lateral);
        }
        else
        {
            ground = player.position + player.forward * Random.Range(aheadMin, aheadMax)
                   + player.right * Random.Range(-8f, 8f);
        }
        ground.y = road != null ? road.transform.position.y : 0f;

        var rock = Instantiate(rockPrefab, ground + Vector3.up * spawnHeight, Random.rotation);
        rock.name = "Roca que cae";
        rock.transform.localScale *= Random.Range(rockScaleMin, rockScaleMax);

        var rb = rock.GetComponent<Rigidbody>();
        if (rb == null) rb = rock.AddComponent<Rigidbody>();
        rb.mass = rockMass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.angularVelocity = Random.insideUnitSphere * 3f;

        var falling = rock.AddComponent<FallingRock>();
        falling.zone = this;
        falling.marker = CreateMarker(ground, rock.transform.localScale.x);

        aliveRocks++;
        Destroy(rock, rockLifeTime);
    }

    GameObject CreateMarker(Vector3 ground, float size)
    {
        if (markerMaterial == null) return null;
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Aviso de roca";
        Destroy(marker.GetComponent<Collider>());
        marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        marker.transform.position = ground + Vector3.up * 0.03f;
        marker.transform.localScale = new Vector3(2.5f * size, 0.01f, 2.5f * size);
        return marker;
    }

    public void RockDestroyed() { aliveRocks = Mathf.Max(0, aliveRocks - 1); }

    void OnGUI()
    {
        if (player == null) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        style.normal.textColor = new Color(1f, 0.35f, 0.2f);
        GUI.Label(new Rect(0, 20, Screen.width, 40), "¡CUIDADO! Caen rocas", style);
        style.fontSize = 20;
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, 60, Screen.width, 30), "Golpes recibidos: " + hits, style);
    }

    // Muestra la zona en la vista Scene como una caja naranja transparente
    void OnDrawGizmos()
    {
        var b = GetComponent<BoxCollider>();
        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(b.center, b.size);
    }
}
