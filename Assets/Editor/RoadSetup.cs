using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú: Tools > Prototype 1 > Construir circuito con rocas
// Arma un circuito cerrado (rectángulo) con 4 carreteras rectas, misma textura que la original,
// con barreras (prefab Prop_Barrier02) por fuera y por dentro, obstáculos en cada recta
// y tramos donde caen rocas del cielo.
// Se puede volver a ejecutar: rehace todo.
//
//  Vista superior (Z hacia arriba):
//
//        ┌──────── Recta 2 ────────┐
//        │                         │
//     Recta 1                   Recta 3
//     (Player                      │
//      sale aquí ↑)                │
//        └──────── Recta 4 ────────┘
public static class RoadSetup
{
    const string ScenePath = "Assets/Scenes/Prototype 1.unity";
    const string ObstaclesFolder = "Assets/Course Library/Obstacles/";
    const string RoadMaterialPath = "Assets/Course Library/_Source_Files/Materials/Road.mat";
    const string MaterialsFolder = "Assets/Materials";
    const string CircuitName = "Circuito";

    // Tamaño del circuito (medido por el centro de la carretera)
    const float RoadWidth = 20f;     // igual que la carretera original
    const float LongSide = 300f;     // rectas 1 y 3 (en Z)
    const float ShortSide = 140f;    // rectas 2 y 4 (en X)
    const float SouthZ = -40f;       // el Player arranca en Z = 0, a 40 m de la esquina

    const string BarrierPrefab = "Prop_Barrier02"; // los bordes son solo este prefab

    // Obstáculos posibles y su masa (10 a 50, como en la práctica)
    static readonly (string prefab, float mass)[] ObstacleTypes =
    {
        ("Prop_Cone_01", 10f),
        ("Barrel_02", 20f),
        ("Crate_01", 30f),
        ("Prop_Barrier02", 40f),
        ("Prop_Spool_02", 40f),
        ("SM_Rock_Boulder_01", 50f),
    };

    // Tramos donde caen rocas: (número de recta, desde, hasta) en metros desde el inicio de esa recta
    static readonly (int segment, float from, float to)[] RockZones =
    {
        (1, 150f, 240f),
        (2, 30f, 110f),
        (3, 100f, 200f),
    };

    const float ObstacleGapMin = 12f;
    const float ObstacleGapMax = 20f;
    const float CornerClearance = 15f;   // sin obstáculos cerca de las esquinas
    const int RandomSeed = 12345;        // misma semilla = mismo recorrido cada vez

    [MenuItem("Tools/Prototype 1/Construir circuito con rocas")]
    public static void Build()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        // Asegurar que exista el Player con su física, script y cámara
        if (GameObject.Find("Player") == null) Prototype1Setup.Setup();
        Prototype1Setup.CleanOld();
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("No se pudo crear el Player.");
            return;
        }
        Undo.RecordObject(player.transform, "Circuito");
        player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Prototype1Setup.AddBoxCollider(player);

        // Quitar lo generado antes (también versiones anteriores) para poder regenerar
        DestroyRoot(CircuitName);
        DestroyRoot("Carretera");
        DestroyRoot("Carretera con curvas");
        DestroyRoot("Pasto");
        DestroyRoot("Obstacles");
        DestroyRoot("Zonas de rocas");

        // Ocultar la carretera corta original (no se borra)
        foreach (var t in AllTransforms())
        {
            if (t.name == "Road" && t.GetComponent<MeshRenderer>() != null && t.GetComponent<RoadBuilder>() == null)
            {
                Undo.RecordObject(t.gameObject, "Circuito");
                t.gameObject.SetActive(false);
            }
        }

        var grass = GetOrCreateMaterial("Pasto", "Universal Render Pipeline/Lit", new Color(0.32f, 0.55f, 0.24f));
        var marker = GetOrCreateMaterial("Aviso de roca", "Universal Render Pipeline/Unlit", new Color(1f, 0.1f, 0.05f));
        var roadMat = AssetDatabase.LoadAssetAtPath<Material>(RoadMaterialPath);

        var circuit = new GameObject(CircuitName);
        Undo.RegisterCreatedObjectUndo(circuit, "Circuito");

        // Las 4 rectas: punto de inicio (centro de la carretera), giro y largo.
        // Cada recta se alarga medio ancho por cada lado para cubrir las esquinas.
        float north = SouthZ + LongSide, east = ShortSide;
        var segments = new[]
        {
            CreateSegment(circuit.transform, 1, new Vector3(0f, 0f, SouthZ),   0f, LongSide,  roadMat),
            CreateSegment(circuit.transform, 2, new Vector3(0f, 0f, north),   90f, ShortSide, roadMat),
            CreateSegment(circuit.transform, 3, new Vector3(east, 0f, north), 180f, LongSide, roadMat),
            CreateSegment(circuit.transform, 4, new Vector3(east, 0f, SouthZ), 270f, ShortSide, roadMat),
        };

        int barrierCount = CreateBarriers(circuit.transform, north, east);

        // Pasto debajo de todo el circuito
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Pasto";
        ground.transform.SetParent(circuit.transform, false);
        ground.GetComponent<MeshRenderer>().sharedMaterial = grass;
        ground.transform.position = new Vector3(east * 0.5f, -0.05f, (SouthZ + north) * 0.5f);
        ground.transform.localScale = new Vector3((ShortSide + 120f) / 10f, 1f, (LongSide + 120f) / 10f);

        int obstacleCount = PlaceObstacles(circuit.transform, segments);
        PlaceRockZones(segments, marker);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = circuit;
        float lap = 2f * (LongSide + ShortSide);
        Debug.Log("Circuito listo: 4 rectas, " + lap + " m por vuelta, " + barrierCount + " barreras, "
                  + obstacleCount + " obstáculos y " + RockZones.Length + " tramos con rocas.");
    }

    static RoadBuilder CreateSegment(Transform parent, int number, Vector3 start, float yaw, float length, Material mat)
    {
        var go = new GameObject("Recta " + number);
        go.SetActive(false); // configurar antes de que se construya
        go.transform.SetParent(parent, false);
        // Pequeña diferencia de altura para que las esquinas superpuestas no parpadeen
        go.transform.position = start + Vector3.up * (0.005f * (number - 1));
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>();
        var road = go.AddComponent<RoadBuilder>();
        road.width = RoadWidth;
        road.startZ = -RoadWidth * 0.5f;
        road.length = length + RoadWidth;
        go.SetActive(true);
        return road;
    }

    // Bordes del circuito: filas del prefab Prop_Barrier02 por fuera de la carretera
    // y alrededor de la isla del centro. Las barreras no llevan Rigidbody: quedan fijas.
    static int CreateBarriers(Transform parent, float north, float east)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObstaclesFolder + BarrierPrefab + ".prefab");
        if (prefab == null)
        {
            Debug.LogError("No se encontró el prefab " + BarrierPrefab);
            return 0;
        }

        // Medir la barrera: largo, grosor y hacia qué eje apunta su lado largo
        var probe = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Bounds size = ModelBounds(probe);
        Object.DestroyImmediate(probe);
        bool longSideIsX = size.size.x >= size.size.z;
        float length = Mathf.Max(size.size.x, size.size.z);
        float depth = Mathf.Min(size.size.x, size.size.z);

        var group = new GameObject("Barreras");
        group.transform.SetParent(parent, false);
        float h = RoadWidth * 0.5f;
        float o = depth * 0.5f; // la barrera queda justo fuera del borde de la carretera
        int count = 0;

        // Exterior
        float x0 = -h - o, x1 = east + h + o, z0 = SouthZ - h - o, z1 = north + h + o;
        count += BarrierLine(group.transform, prefab, new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x1, 0f, z0), new Vector3(x0, 0f, z0), length, longSideIsX);

        // Interior (isla del centro)
        x0 = h + o; x1 = east - h - o; z0 = SouthZ + h + o; z1 = north - h - o;
        count += BarrierLine(group.transform, prefab, new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0), length, longSideIsX);
        count += BarrierLine(group.transform, prefab, new Vector3(x1, 0f, z0), new Vector3(x0, 0f, z0), length, longSideIsX);
        return count;
    }

    // Coloca barreras una tras otra desde "from" hasta "to", sin huecos
    static int BarrierLine(Transform parent, GameObject prefab, Vector3 from, Vector3 to, float length, bool longSideIsX)
    {
        Vector3 dir = (to - from).normalized;
        float distance = Vector3.Distance(from, to);
        int n = Mathf.Max(1, Mathf.CeilToInt(distance / length));
        float step = distance / n;
        Quaternion rot = Quaternion.FromToRotation(longSideIsX ? Vector3.right : Vector3.forward, dir);

        for (int i = 0; i < n; i++)
        {
            Vector3 target = from + dir * (step * (i + 0.5f));
            var barrier = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            barrier.transform.SetPositionAndRotation(target, rot);

            // Centrar el modelo en el punto y apoyarlo en el suelo
            Bounds b = ModelBounds(barrier);
            Vector3 fix = target - b.center;
            fix.y = 0.02f - b.min.y;
            barrier.transform.position += fix;
        }
        return n;
    }

    static Bounds ModelBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static int PlaceObstacles(Transform parent, RoadBuilder[] segments)
    {
        var rng = new System.Random(RandomSeed);
        var group = new GameObject("Obstacles");
        group.transform.SetParent(parent, false);

        var prefabs = new List<(GameObject go, float mass)>();
        foreach (var (name, mass) in ObstacleTypes)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(ObstaclesFolder + name + ".prefab");
            if (p != null) prefabs.Add((p, mass));
        }

        int count = 0;
        float maxLateral = RoadWidth * 0.5f - 2.5f;
        for (int s = 0; s < segments.Length; s++)
        {
            var road = segments[s];
            float straight = road.length - RoadWidth;         // largo sin las esquinas
            float zStart = CornerClearance;
            if (s == 0) zStart = -SouthZ + 30f;               // espacio libre delante del Player
            for (float z = zStart; z < straight - CornerClearance; z += Range(rng, ObstacleGapMin, ObstacleGapMax))
            {
                // En los tramos de rocas hay menos obstáculos fijos
                if (InRockZone(s + 1, z) && rng.NextDouble() < 0.5) continue;

                // A veces dos obstáculos en la misma línea para obligar a zigzaguear
                int perRow = rng.NextDouble() < 0.3 ? 2 : 1;
                for (int k = 0; k < perRow; k++)
                {
                    var (prefab, mass) = prefabs[rng.Next(prefabs.Count)];
                    var obstacle = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                    obstacle.transform.position = road.PointAt(z, Range(rng, -maxLateral, maxLateral));
                    obstacle.transform.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                    SitOnGround(obstacle, road.transform.position.y);

                    var rb = obstacle.AddComponent<Rigidbody>();
                    rb.mass = mass;
                    if (obstacle.GetComponentInChildren<Collider>() == null) obstacle.AddComponent<BoxCollider>();
                    count++;
                }
            }
        }
        return count;
    }

    static void PlaceRockZones(RoadBuilder[] segments, Material marker)
    {
        var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObstaclesFolder + "SM_Rock_Boulder_01.prefab");
        for (int i = 0; i < RockZones.Length; i++)
        {
            var (segment, from, to) = RockZones[i];
            var road = segments[segment - 1];

            // La zona es hija de su recta, así queda alineada con ella
            var zoneGO = new GameObject("Zona de rocas " + (i + 1));
            zoneGO.transform.SetParent(road.transform, false);
            zoneGO.transform.localPosition = new Vector3(0f, 0f, (from + to) * 0.5f);

            var box = zoneGO.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 8f, 0f);
            box.size = new Vector3(RoadWidth + 4f, 20f, to - from);

            var zone = zoneGO.AddComponent<RockFallZone>();
            zone.road = road;
            zone.rockPrefab = rockPrefab;
            zone.markerMaterial = marker;
            // Cada zona es un poco más difícil que la anterior
            zone.spawnInterval = 0.8f - 0.15f * i;
            zone.aimAtPlayerChance = 0.3f + 0.1f * i;
        }
    }

    static bool InRockZone(int segment, float z)
    {
        foreach (var r in RockZones)
            if (r.segment == segment && z >= r.from && z <= r.to) return true;
        return false;
    }

    // Apoya el objeto sobre el suelo usando el borde inferior de su modelo
    static void SitOnGround(GameObject go, float groundY)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        go.transform.position += Vector3.up * (groundY + 0.02f - b.min.y);
    }

    static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    static void DestroyRoot(string name)
    {
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == name) Undo.DestroyObjectImmediate(root);
    }

    static IEnumerable<Transform> AllTransforms()
    {
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                yield return t;
    }

    static Material GetOrCreateMaterial(string name, string shaderName, Color color)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        var shader = Shader.Find(shaderName);
        if (shader == null) shader = Shader.Find("Standard");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
