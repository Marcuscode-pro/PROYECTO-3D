using UnityEngine;

// Genera una carretera recta (malla + collider) a lo largo de su eje Z local.
// Usa el mismo material y la misma textura que la carretera original del Prototype 1.
// Cambia los valores en el Inspector y la carretera se reconstruye sola.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class RoadBuilder : MonoBehaviour
{
    [Header("Tamaño")]
    public float length = 600f;   // largo total en Z
    public float width = 20f;     // ancho de la carretera (la original mide 20)
    public float startZ = -20f;   // dónde empieza, en Z local

    [Header("Textura")]
    public float metersPerTextureRepeat = 200f; // igual que la carretera original

    Mesh roadMesh;
    bool dirty;

    public float EndZ => startZ + length;

    // Centro de la carretera para un Z dado (Z local de esta recta)
    public Vector3 CenterAt(float z)
    {
        return transform.TransformPoint(new Vector3(0f, 0f, z));
    }

    // Punto sobre la carretera: lateral negativo = izquierda, positivo = derecha
    public Vector3 PointAt(float z, float lateral)
    {
        return transform.TransformPoint(new Vector3(lateral, 0f, z));
    }

    void OnEnable() { Build(); }
    void OnValidate() { dirty = true; }

    void Update()
    {
        if (dirty) { dirty = false; Build(); }
    }

    void OnDestroy()
    {
        if (roadMesh != null) DestroyImmediate(roadMesh);
    }

    [ContextMenu("Reconstruir carretera")]
    public void Build()
    {
        float half = width * 0.5f;
        float z0 = startZ, z1 = EndZ;
        float u = length / metersPerTextureRepeat;

        // Un rectángulo plano: 4 vértices, 2 triángulos
        if (roadMesh == null)
            roadMesh = new Mesh { name = "RoadMesh", hideFlags = HideFlags.DontSave };
        roadMesh.Clear();
        roadMesh.vertices = new[]
        {
            new Vector3(-half, 0f, z0), new Vector3(half, 0f, z0),
            new Vector3(-half, 0f, z1), new Vector3(half, 0f, z1),
        };
        roadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(u, 0f), new Vector2(u, 1f) };
        roadMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        roadMesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        roadMesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = roadMesh;
        var col = GetComponent<MeshCollider>();
        col.sharedMesh = null;
        col.sharedMesh = roadMesh;
    }
}
