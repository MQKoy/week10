using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class RacingCarBuilder
{
    const string Folder = "Assets/RacingCar/Generated";
    const float Radius = 0.38f;
    const float Width = 0.32f;
    const int IgnoreRaycastLayer = 2;

    const float FinishZ = 175f;
    const float HalfTrackWidth = 20f;
    static readonly Bounds CourseBounds = new Bounds(new Vector3(0f, 40f, 90f), new Vector3(HalfTrackWidth * 2f, 100f, 230f));

    enum Style { Roadster, Rally, GT }

    class CarSpec
    {
        public string name, description;
        public Color paint;
        public Style style;
        public float mass, engineForce, brakeForce, maxSpeed, maxSteer, highSpeedSteer;
        public float antiRoll, downforce, centerOfMassY;
        public float spring, damper, maxLength, minLength, sideGrip, friction;
        public bool frontDriven, rearDriven;
    }

    static readonly CarSpec[] Specs =
    {
        new CarSpec
        {
            name = "Roadster", style = Style.Roadster, paint = new Color(0.85f, 0.08f, 0.08f),
            description = "Balanced all-rounder with all-wheel drive. Predictable and forgiving on the bumps.",
            mass = 1200f, engineForce = 9000f, brakeForce = 14000f, maxSpeed = 180f,
            maxSteer = 32f, highSpeedSteer = 8f, antiRoll = 9000f, downforce = 2.5f, centerOfMassY = -0.15f,
            spring = 30000f, damper = 4000f, maxLength = 0.40f, minLength = 0.10f, sideGrip = 0.50f, friction = 1.4f,
            frontDriven = true, rearDriven = true
        },
        new CarSpec
        {
            name = "Rally Raider", style = Style.Rally, paint = new Color(1f, 0.5f, 0.05f),
            description = "Long-travel soft suspension and big grip. Slower on the straights but shrugs off rough ground.",
            mass = 1300f, engineForce = 8500f, brakeForce = 14000f, maxSpeed = 150f,
            maxSteer = 34f, highSpeedSteer = 10f, antiRoll = 7000f, downforce = 2.0f, centerOfMassY = -0.20f,
            spring = 24000f, damper = 4400f, maxLength = 0.50f, minLength = 0.10f, sideGrip = 0.62f, friction = 1.7f,
            frontDriven = true, rearDriven = true
        },
        new CarSpec
        {
            name = "Bullet GT", style = Style.GT, paint = new Color(0.1f, 0.45f, 1f),
            description = "Light, stiff and very fast. Rear-wheel drive with low grip: easy to slide, hard to master.",
            mass = 1000f, engineForce = 14000f, brakeForce = 16000f, maxSpeed = 250f,
            maxSteer = 26f, highSpeedSteer = 5f, antiRoll = 12000f, downforce = 4.0f, centerOfMassY = -0.15f,
            spring = 38000f, damper = 5200f, maxLength = 0.30f, minLength = 0.10f, sideGrip = 0.38f, friction = 1.25f,
            frontDriven = false, rearDriven = true
        },
    };

    [MenuItem("Tools/Build Racing Car")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode first.");
            return;
        }

        Directory.CreateDirectory(Folder + "/Cars");
        Directory.CreateDirectory("Assets/RacingCar/Videos");
        AssetDatabase.Refresh();

        Material tread = MakeMaterial("Tread", Color.white, SaveTexture("WheelTread", 128, 128, TreadPixel));
        Material side = MakeMaterial("WheelSide", Color.white, SaveTexture("WheelSide", 512, 512, SidePixel));
        Material ground = MakeMaterial("Ground", Color.white, SaveTexture("GroundGrid", 256, 256, GroundPixel));
        ground.mainTextureScale = new Vector2(50f, 100f);
        EditorUtility.SetDirty(ground);

        Texture2D checker = SaveTexture("Checker", 128, 128, CheckerPixel);
        Material finishStrip = MakeMaterial("FinishStrip", Color.white, checker);
        finishStrip.mainTextureScale = new Vector2(HalfTrackWidth, 1.5f);
        Material finishBanner = MakeMaterial("FinishBanner", Color.white, checker);
        finishBanner.mainTextureScale = new Vector2(HalfTrackWidth, 1f);
        EditorUtility.SetDirty(finishStrip);
        EditorUtility.SetDirty(finishBanner);

        Material dark = MakeMaterial("CarDark", new Color(0.08f, 0.09f, 0.11f), null);
        Material yellow = MakeMaterial("CarYellow", new Color(1f, 0.8f, 0.1f), null);
        Material obstacle = MakeMaterial("Obstacle", new Color(0.95f, 0.65f, 0.1f), null);
        Material startLine = MakeMaterial("StartLine", Color.white, null);
        Material edge = MakeMaterial("TrackEdge", new Color(0.9f, 0.1f, 0.1f), null);

        Mesh wheelMesh = MakeWheelMesh();
        AssetDatabase.CreateAsset(wheelMesh, Folder + "/WheelMesh.asset");

        GameObject[] prefabs = new GameObject[Specs.Length];
        for (int i = 0; i < Specs.Length; i++)
        {
            Material paint = MakeMaterial("CarPaint_" + Specs[i].name.Replace(" ", ""), Specs[i].paint, null);
            prefabs[i] = BuildCarPrefab(Specs[i], wheelMesh, tread, side, paint, dark, yellow);
        }

        foreach (string old in new[] { "RaycastRacingCar", "TestTrack", "RaceManager", "StartPoint", "FinishLine" })
            DestroyIfExists(old);

        Transform start = new GameObject("StartPoint").transform;
        BuildTrack(ground, obstacle, startLine, edge, finishStrip, finishBanner);
        FinishLine finish = BuildFinishTrigger();

        FollowCamera follow;
        Camera camera = SetupCameraAndLight(out follow);
        BuildRaceManager(prefabs, start, finish, camera, follow);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(start.gameObject.scene);
        Selection.activeGameObject = GameObject.Find("RaceManager");
        Debug.Log("Racing game built. Save the scene, press Play and pick a car.");
    }

    [MenuItem("Tools/Racing Car/Clear Leaderboard")]
    public static void ClearLeaderboard()
    {
        Leaderboard.Clear();
        Debug.Log("Leaderboard cleared.");
    }


    static GameObject BuildCarPrefab(CarSpec spec, Mesh wheelMesh, Material tread, Material side,
                                     Material paint, Material dark, Material yellow)
    {
        GameObject car = new GameObject(spec.name);

        Rigidbody body = car.AddComponent<Rigidbody>();
        body.mass = spec.mass;
        body.linearDamping = 0.02f;
        body.angularDamping = 0.5f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        BoxCollider box = car.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.25f, 0f);
        box.size = new Vector3(1.5f, 0.45f, 3.8f);

        Transform t = car.transform;
        Part(t, "Chassis", new Vector3(0f, 0.22f, 0f), new Vector3(1.45f, 0.35f, 3.6f), paint);
        Part(t, "Nose", new Vector3(0f, 0.13f, 2.05f), new Vector3(1.1f, 0.16f, 0.55f), paint);
        Part(t, "FrontSplitter", new Vector3(0f, 0.04f, 2.3f), new Vector3(1.8f, 0.07f, 0.35f), dark);

        switch (spec.style)
        {
            case Style.Roadster:
                Part(t, "Cockpit", new Vector3(0f, 0.58f, -0.35f), new Vector3(1.05f, 0.4f, 1.35f), dark);
                Part(t, "Spoiler", new Vector3(0f, 0.82f, -1.8f), new Vector3(1.8f, 0.07f, 0.4f), dark);
                Part(t, "SpoilerPostL", new Vector3(-0.55f, 0.6f, -1.75f), new Vector3(0.08f, 0.45f, 0.15f), dark);
                Part(t, "SpoilerPostR", new Vector3(0.55f, 0.6f, -1.75f), new Vector3(0.08f, 0.45f, 0.15f), dark);
                break;

            case Style.Rally:
                Part(t, "Cockpit", new Vector3(0f, 0.68f, -0.2f), new Vector3(1.2f, 0.6f, 1.7f), dark);
                Part(t, "RoofLights", new Vector3(0f, 1.04f, 0.1f), new Vector3(1.0f, 0.1f, 0.25f), yellow);
                Part(t, "Spoiler", new Vector3(0f, 0.9f, -1.8f), new Vector3(1.5f, 0.07f, 0.35f), dark);
                Part(t, "SpoilerPostL", new Vector3(-0.5f, 0.65f, -1.75f), new Vector3(0.08f, 0.55f, 0.15f), dark);
                Part(t, "SpoilerPostR", new Vector3(0.5f, 0.65f, -1.75f), new Vector3(0.08f, 0.55f, 0.15f), dark);
                break;

            case Style.GT:
                Part(t, "Cockpit", new Vector3(0f, 0.5f, -0.2f), new Vector3(0.9f, 0.28f, 1.2f), dark);
                Part(t, "Stripe", new Vector3(0f, 0.405f, 0.3f), new Vector3(0.3f, 0.02f, 3.0f), yellow);
                Part(t, "Wing", new Vector3(0f, 1.0f, -1.85f), new Vector3(2.0f, 0.08f, 0.5f), dark);
                Part(t, "WingPostL", new Vector3(-0.7f, 0.7f, -1.8f), new Vector3(0.08f, 0.65f, 0.15f), dark);
                Part(t, "WingPostR", new Vector3(0.7f, 0.7f, -1.8f), new Vector3(0.08f, 0.65f, 0.15f), dark);
                break;
        }

        RaycastCarController controller = car.AddComponent<RaycastCarController>();
        controller.engineForce = spec.engineForce;
        controller.brakeForce = spec.brakeForce;
        controller.maxSpeedKmh = spec.maxSpeed;
        controller.maxSteerAngle = spec.maxSteer;
        controller.highSpeedSteerAngle = spec.highSpeedSteer;
        controller.antiRollStrength = spec.antiRoll;
        controller.downforce = spec.downforce;
        controller.centerOfMass = new Vector3(0f, spec.centerOfMassY, 0f);

        string[] names = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float x = i % 2 == 0 ? -0.95f : 0.95f;
            float z = front ? 1.35f : -1.35f;

            GameObject mount = new GameObject(names[i]);
            mount.transform.SetParent(t, false);
            mount.transform.localPosition = new Vector3(x, 0.1f, z);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(mount.transform, false);
            visual.transform.localPosition = Vector3.down * spec.maxLength;
            visual.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = new[] { tread, side };

            RaycastWheel wheel = mount.AddComponent<RaycastWheel>();
            wheel.visual = visual.transform;
            wheel.radius = Radius;
            wheel.steers = front;
            wheel.driven = front ? spec.frontDriven : spec.rearDriven;
            wheel.handbrakeWheel = !front;
            wheel.springStrength = spec.spring;
            wheel.damperStrength = spec.damper;
            wheel.maxLength = spec.maxLength;
            wheel.minLength = spec.minLength;
            wheel.sideGrip = spec.sideGrip;
            wheel.friction = spec.friction;
            controller.wheels[i] = wheel;
        }

        CarProfile profile = car.AddComponent<CarProfile>();
        profile.displayName = spec.name;
        profile.description = spec.description;
        profile.accent = spec.paint;

        foreach (Transform child in car.GetComponentsInChildren<Transform>())
            child.gameObject.layer = IgnoreRaycastLayer;

        string path = $"{Folder}/Cars/{spec.name.Replace(" ", "")}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(car, path);
        Object.DestroyImmediate(car);
        return prefab;
    }

    static void Part(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Mesh MakeWheelMesh()
    {
        const int segments = 48;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tread = new List<int>();
        var sides = new List<int>();
        float half = Width * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 n = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
            for (int s = 0; s < 2; s++)
            {
                vertices.Add(n * Radius + Vector3.right * (s == 0 ? -half : half));
                normals.Add(n);
                uvs.Add(new Vector2(i * 10f / segments, s));
            }
        }
        for (int i = 0; i < segments; i++)
        {
            int v = i * 2;
            Triangle(tread, vertices, v, v + 1, v + 2, normals[v]);
            Triangle(tread, vertices, v + 1, v + 3, v + 2, normals[v + 1]);
        }

        for (int s = -1; s <= 1; s += 2)
        {
            int center = vertices.Count;
            vertices.Add(Vector3.right * (s * half));
            normals.Add(Vector3.right * s);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float y = Mathf.Cos(a), z = Mathf.Sin(a);
                vertices.Add(new Vector3(s * half, y * Radius, z * Radius));
                normals.Add(Vector3.right * s);
                uvs.Add(new Vector2(0.5f + s * z * 0.5f, 0.5f + y * 0.5f));
            }
            for (int i = 1; i <= segments; i++)
                Triangle(sides, vertices, center, center + i, center + i + 1, Vector3.right * s);
        }

        Mesh mesh = new Mesh { name = "WheelMesh" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(tread, 0);
        mesh.SetTriangles(sides, 1);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static void Triangle(List<int> list, List<Vector3> v, int a, int b, int c, Vector3 facing)
    {
        bool correct = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), facing) > 0f;
        list.Add(a);
        list.Add(correct ? b : c);
        list.Add(correct ? c : b);
    }

    static Color TreadPixel(float u, float v)
    {
        bool chevron = Mathf.Repeat(u + Mathf.Abs(v - 0.5f) * 0.9f, 0.5f) < 0.1f;
        bool channel = Mathf.Abs(v - 0.5f) < 0.035f || Mathf.Abs(Mathf.Abs(v - 0.5f) - 0.33f) < 0.025f;
        if (chevron || channel) return new Color(0.02f, 0.02f, 0.02f);
        float grain = Mathf.PerlinNoise(u * 60f, v * 60f) * 0.05f;
        return new Color(0.13f + grain, 0.13f + grain, 0.14f + grain);
    }

    static Color SidePixel(float u, float v)
    {
        float x = u * 2f - 1f, y = v * 2f - 1f;
        float r = Mathf.Sqrt(x * x + y * y);
        float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;

        if (r > 0.68f)
        {
            bool stripe = r > 0.80f && r < 0.87f && Mathf.Abs(Mathf.DeltaAngle(angle, 90f)) % 180f < 50f;
            bool bottom = r > 0.80f && r < 0.87f && Mathf.Abs(Mathf.DeltaAngle(angle, -90f)) < 50f;
            return stripe || bottom ? new Color(1f, 0.8f, 0.05f) : new Color(0.09f, 0.09f, 0.1f);
        }
        if (r > 0.61f) return new Color(0.85f, 0.87f, 0.9f);
        if (r < 0.07f) return new Color(0.85f, 0.1f, 0.1f);
        if (r < 0.19f) return new Color(0.7f, 0.72f, 0.75f);

        float toSpoke = Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round((angle - 90f) / 72f) * 72f + 90f));
        if (toSpoke * Mathf.Deg2Rad * r < 0.065f)
        {
            bool marked = Mathf.Abs(Mathf.DeltaAngle(angle, 90f)) < 36f && r > 0.48f;
            return marked ? new Color(0.1f, 0.6f, 1f) : new Color(0.75f, 0.77f, 0.8f);
        }
        return new Color(0.16f, 0.16f, 0.18f);
    }

    static Color GroundPixel(float u, float v)
    {
        if (u < 0.02f || v < 0.02f) return new Color(0.55f, 0.55f, 0.55f);
        float g = 0.22f + Mathf.PerlinNoise(u * 40f, v * 40f) * 0.08f;
        return new Color(g, g, g);
    }

    static Color CheckerPixel(float u, float v)
    {
        bool white = ((int)(u * 2f) + (int)(v * 2f)) % 2 == 0;
        return white ? Color.white : new Color(0.05f, 0.05f, 0.05f);
    }

    static Texture2D SaveTexture(string name, int width, int height, System.Func<float, float, Color> pixel)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, pixel((x + 0.5f) / width, (y + 0.5f) / height));

        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeMaterial(string name, Color color, Texture2D texture)
    {
        RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
        string shaderName = "Standard";
        if (pipeline != null)
            shaderName = pipeline.GetType().Name.Contains("HD") ? "HDRP/Lit" : "Universal Render Pipeline/Lit";

        Material material = new Material(Shader.Find(shaderName));
        material.color = color;
        material.mainTexture = texture;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.2f);
        AssetDatabase.CreateAsset(material, $"{Folder}/{name}.mat");
        return material;
    }


    static void BuildTrack(Material ground, Material obstacle, Material startLine, Material edge,
                           Material finishStrip, Material finishBanner)
    {
        Transform track = new GameObject("TestTrack").transform;
        float width = HalfTrackWidth * 2f;

        Box(track, "Ground", new Vector3(0f, -0.5f, 100f), new Vector3(150f, 1f, 300f), Vector3.zero, ground, true);

        for (int i = 0; i < 8; i++)
            Bump(track, new Vector3(i % 2 == 0 ? -1.2f : 1.2f, 0f, 20f + i * 3f), 2f, 0.18f, obstacle);

        for (int i = 0; i < 4; i++)
            Bump(track, new Vector3(0f, 0f, 55f + i * 6f), 8f, 0.14f, obstacle);

        Random.InitState(7);
        for (int i = 0; i < 70; i++)
        {
            Vector3 p = new Vector3(Random.Range(-4f, 4f), -0.04f, Random.Range(85f, 105f));
            Vector3 r = new Vector3(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
            Box(track, "Rock", p, new Vector3(1.1f, 0.18f, 1.1f), r, obstacle, true);
        }

        Box(track, "Ramp", new Vector3(0f, 0.45f, 130f), new Vector3(8f, 0.3f, 9f), new Vector3(-8f, 0f, 0f), obstacle, true);

        Box(track, "SideSlope", new Vector3(10f, 0.3f, 45f), new Vector3(7f, 0.3f, 40f), new Vector3(0f, 0f, 9f), obstacle, true);

        Box(track, "StartLine", new Vector3(0f, 0.02f, 3.5f), new Vector3(width, 0.04f, 0.6f), Vector3.zero, startLine, false);
        Box(track, "EdgeLeft", new Vector3(-HalfTrackWidth, 0.02f, 90f), new Vector3(0.4f, 0.04f, 230f), Vector3.zero, edge, false);
        Box(track, "EdgeRight", new Vector3(HalfTrackWidth, 0.02f, 90f), new Vector3(0.4f, 0.04f, 230f), Vector3.zero, edge, false);
        Box(track, "EdgeBack", new Vector3(0f, 0.02f, -25f), new Vector3(width, 0.04f, 0.4f), Vector3.zero, edge, false);
        Box(track, "EdgeFar", new Vector3(0f, 0.02f, 205f), new Vector3(width, 0.04f, 0.4f), Vector3.zero, edge, false);

        Box(track, "FinishStrip", new Vector3(0f, 0.03f, FinishZ), new Vector3(width, 0.04f, 3f), Vector3.zero, finishStrip, false);
        Box(track, "FinishPostL", new Vector3(-HalfTrackWidth, 4f, FinishZ), new Vector3(0.6f, 8f, 0.6f), Vector3.zero, edge, false);
        Box(track, "FinishPostR", new Vector3(HalfTrackWidth, 4f, FinishZ), new Vector3(0.6f, 8f, 0.6f), Vector3.zero, edge, false);
        Box(track, "FinishBanner", new Vector3(0f, 8f, FinishZ), new Vector3(width + 0.6f, 1.5f, 0.4f), Vector3.zero, finishBanner, false);
    }

    static FinishLine BuildFinishTrigger()
    {
        GameObject go = new GameObject("FinishLine");
        go.transform.position = new Vector3(0f, 9f, FinishZ);

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(HalfTrackWidth * 2f, 20f, 2f);

        return go.AddComponent<FinishLine>();
    }

    static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Vector3 rotation,
                          Material material, bool collider)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        if (!collider) Object.DestroyImmediate(box.GetComponent<Collider>());
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(position, Quaternion.Euler(rotation));
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    static void Bump(Transform parent, Vector3 position, float length, float height, Material material)
    {
        const float diameter = 0.8f;
        GameObject bump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bump.name = "Bump";
        Object.DestroyImmediate(bump.GetComponent<Collider>());
        bump.AddComponent<MeshCollider>().convex = true;
        bump.transform.SetParent(parent, false);
        bump.transform.SetPositionAndRotation(position + Vector3.up * (height - diameter * 0.5f),
                                              Quaternion.Euler(0f, 0f, 90f));
        bump.transform.localScale = new Vector3(diameter, length * 0.5f, diameter);
        bump.GetComponent<Renderer>().sharedMaterial = material;
    }


    static Camera SetupCameraAndLight(out FollowCamera follow)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
            camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        follow = camera.GetComponent<FollowCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<FollowCamera>();
        follow.target = null;
        follow.enabled = false;

        if (Object.FindAnyObjectByType<Light>() == null)
        {
            Light light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        return camera;
    }

    static void BuildRaceManager(GameObject[] prefabs, Transform start, FinishLine finish, Camera camera, FollowCamera follow)
    {
        GameObject go = new GameObject("RaceManager");
        RaceManager manager = go.AddComponent<RaceManager>();
        manager.carPrefabs = prefabs;
        manager.startPoint = start;
        manager.finishLine = finish;
        manager.cam = camera;
        manager.followCamera = follow;
        manager.courseBounds = CourseBounds;
        EditorUtility.SetDirty(manager);
    }

    static void DestroyIfExists(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);
    }
}
