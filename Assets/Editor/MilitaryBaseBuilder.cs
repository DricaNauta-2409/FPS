using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Gerar Base Militar
// Duplica Assets/Scenes/cena.unity como Assets/Scenes/BaseMilitar.unity, remove o mapa antigo
// e monta uma base militar completa com os prefabs do projeto. Pode rodar de novo quando quiser
// (ele recria a cena do zero a partir da "cena").
public static class MilitaryBaseBuilder
{
    const string SourceScene = "Assets/Scenes/cena.unity";
    const string TargetScene = "Assets/Scenes/IA/BaseMilitar.unity";
    const string P = "Assets/Prefabs/";

    static Transform _root;
    static System.Random _rng;
    static Transform _player;
    static readonly List<string> _missing = new List<string>();

    [MenuItem("Tools/Gerar Base Militar")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null &&
            !EditorUtility.DisplayDialog("Base Militar", "BaseMilitar.unity já existe. Recriar do zero?", "Recriar", "Cancelar"))
            return;

        if (!AssetDatabase.IsValidFolder("Assets/Scenes/IA")) AssetDatabase.CreateFolder("Assets/Scenes", "IA");
        AssetDatabase.DeleteAsset(TargetScene);
        if (!AssetDatabase.CopyAsset(SourceScene, TargetScene))
        {
            EditorUtility.DisplayDialog("Base Militar", "Não consegui copiar " + SourceScene, "OK");
            return;
        }
        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        _rng = new System.Random(1337);
        _missing.Clear();

        // ---------- Limpa o mapa antigo ----------
        foreach (var e in Object.FindObjectsOfType<Enemy>(true))
        {
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(e.gameObject) ?? e.gameObject;
            Object.DestroyImmediate(root);
        }
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "Map" || go.name == "Water")
                Object.DestroyImmediate(go);

        var pm = Object.FindObjectOfType<PlayerMovement>(true);
        _player = pm ? pm.transform : null;

        _root = new GameObject("BaseMilitar").transform;

        try
        {
            EditorUtility.DisplayProgressBar("Base Militar", "Chão e montanhas", 0.1f);
            BuildGround();
            BuildMountainsAndForest();
            EditorUtility.DisplayProgressBar("Base Militar", "Muralha e torres", 0.25f);
            BuildPerimeter();
            BuildGate();
            EditorUtility.DisplayProgressBar("Base Militar", "Prédios", 0.4f);
            BuildRoads();
            BuildAirfield();
            BuildMotorPool();
            BuildBarracks();
            BuildCommandCenter();
            BuildContainerYard();
            BuildShootingRange();
            BuildArtillery();
            BuildTrainingCourse();
            EditorUtility.DisplayProgressBar("Base Militar", "Ruínas, lago e acampamento", 0.6f);
            BuildOldOutpost();
            BuildLake();
            BuildWinterCamp();
            BuildScatter();
            EditorUtility.DisplayProgressBar("Base Militar", "Inimigos", 0.75f);
            PlaceEnemies();
            PlacePlayer();
            new GameObject("GameFlow").AddComponent<GameFlow>();
            EditorUtility.DisplayProgressBar("Base Militar", "NavMesh", 0.9f);
            BakeNavMesh();
        }
        finally { EditorUtility.ClearProgressBar(); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();

        string msg = "Base militar gerada em " + TargetScene + ".";
        if (_missing.Count > 0) msg += "\n\nPrefabs não encontrados (pulados):\n" + string.Join("\n", _missing.Distinct());
        Debug.Log(msg);
        EditorUtility.DisplayDialog("Base Militar", msg, "OK");
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    static T Pick<T>(params T[] items) => items[_rng.Next(items.Length)];

    static Transform Group(string name, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent ? parent : _root, false);
        return t;
    }

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>
    /// Instancia um prefab, ajusta a escala para que o maior lado horizontal tenha
    /// "size" metros (0 = escala original) e apoia no chão em "pos".
    /// </summary>
    static GameObject Place(string path, Vector3 pos, float rotY, float size, Transform parent, bool collider = true, bool fitHeight = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + path + ".prefab")
                  ?? AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { _missing.Add(path); return null; }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        var t = go.transform;
        t.position = Vector3.zero;
        t.rotation = Quaternion.identity;

        if (size > 0)
        {
            var b0 = GetBounds(go);
            float dim = fitHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z);
            if (dim > 0.0001f) t.localScale = t.localScale * (size / dim);
        }

        t.rotation = Quaternion.Euler(0, rotY, 0);
        var b = GetBounds(go);
        t.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);

        if (collider && go.GetComponentInChildren<Collider>() == null)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null && mf.GetComponent<Renderer>() is MeshRenderer)
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static GameObject Fx(string path, Vector3 pos, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Effects/VFX/Prefabs/" + path + ".prefab");
        if (prefab == null) { _missing.Add("Effects/VFX/Prefabs/" + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        return go;
    }

    static void PointLight(Vector3 pos, Color c, float range, float intensity, Transform parent)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.range = range;
        l.intensity = intensity;
    }

    // Planta (layout) da base, em metros. Centro = (0,0). Portão ao sul (z negativo).
    const float Half = 90f;        // muro quadrado de 180 x 180 m

    // =====================================================================
    // Seções
    // =====================================================================

    static void BuildGround()
    {
        var g = Group("Chao");
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Terreno";
        ground.transform.SetParent(g, false);
        ground.transform.localScale = new Vector3(60, 1, 60); // 600 x 600 m
        GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);

        // Tenta usar o material do prefab "Ground" do projeto
        var gp = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Objects/Ground.prefab");
        var mr = gp ? gp.GetComponentInChildren<MeshRenderer>() : null;
        var rend = ground.GetComponent<MeshRenderer>();
        if (mr && mr.sharedMaterial)
        {
            var mat = new Material(mr.sharedMaterial) { name = "BaseMilitar_Ground" };
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(120, 120));
            AssetDatabase.DeleteAsset("Assets/Scenes/IA/BaseMilitar_Ground.mat");
            AssetDatabase.CreateAsset(mat, "Assets/Scenes/IA/BaseMilitar_Ground.mat");
            rend.sharedMaterial = mat;
        }
        else
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "BaseMilitar_Ground" };
            mat.SetColor("_BaseColor", new Color(0.36f, 0.38f, 0.26f));
            AssetDatabase.DeleteAsset("Assets/Scenes/IA/BaseMilitar_Ground.mat");
            AssetDatabase.CreateAsset(mat, "Assets/Scenes/IA/BaseMilitar_Ground.mat");
            rend.sharedMaterial = mat;
        }

        // Pátio central de concreto
        var pad = GameObject.CreatePrimitive(PrimitiveType.Plane);
        pad.name = "PatioConcreto";
        pad.transform.SetParent(g, false);
        pad.transform.position = new Vector3(0, 0.02f, 0);
        pad.transform.localScale = new Vector3(17, 1, 17);
        var padMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "BaseMilitar_Concreto" };
        padMat.SetColor("_BaseColor", new Color(0.45f, 0.45f, 0.43f));
        padMat.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.DeleteAsset("Assets/Scenes/IA/BaseMilitar_Concreto.mat");
        AssetDatabase.CreateAsset(padMat, "Assets/Scenes/IA/BaseMilitar_Concreto.mat");
        pad.GetComponent<MeshRenderer>().sharedMaterial = padMat;
        Object.DestroyImmediate(pad.GetComponent<Collider>());
        GameObjectUtility.SetStaticEditorFlags(pad, StaticEditorFlags.BatchingStatic);
    }

    static void BuildMountainsAndForest()
    {
        var g = Group("Montanhas");
        string[] mountains = { "Scenary/Prefab_Mountain_2", "Scenary/Prefab_Mountain_20", "Scenary/Prefab_Mountain_22",
                               "Scenary/Prefab_Mountain_23", "Scenary/Prefab_Mountain_27", "Scenary/Prefab_Mountain_47" };
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * Mathf.PI * 2 + R(-0.08f, 0.08f);
            float r = R(210, 250);
            Place(mountains[i % mountains.Length], new Vector3(Mathf.Cos(a) * r, -2, Mathf.Sin(a) * r), R(0, 360), R(90, 130), g, false);
        }

        var f = Group("Floresta");
        string[] trees = { "Vegetation/PineTree", "Vegetation/PinesTree_01 Variant", "Vegetation/PinesTree_02", "Vegetation/PinesTree_03" };
        for (int i = 0; i < 220; i++)
        {
            float a = R(0, Mathf.PI * 2);
            float r = R(115, 195);
            var pos = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            if (pos.z < -100 && Mathf.Abs(pos.x) < 14) continue;          // estrada de acesso
            if (Vector3.Distance(pos, new Vector3(-150, 0, -40)) < 40) continue; // lago
            if (Vector3.Distance(pos, new Vector3(150, 0, 20)) < 45) continue;   // ruínas
            Place(Pick(trees), pos, R(0, 360), R(9, 16), f, true, true);
        }
        string[] small = { "Vegetation/Broadleaf_Shrub_01_Var4_Prefab", "Vegetation/GreenBush_Var01_Prefab", "Vegetation/Fern_var01_Prefab",
                           "Vegetation/Fern_var02_Prefab", "Vegetation/Fern_var03_Prefab", "Vegetation/TreeStump02_PBS",
                           "Vegetation/TreeStump03_PBS", "Vegetation/TreeStump04_PBS", "Vegetation/Stones01_PBS",
                           "Vegetation/Stones02_PBS", "Vegetation/Stones03_PBS", "Vegetation/pf_boulder_01",
                           "Vegetation/pf_boulder_01_040", "Vegetation/pf_boulder_01_150", "Vegetation/pf_boulder_02_015",
                           "Vegetation/pf_boulder_02_025" };
        for (int i = 0; i < 160; i++)
        {
            float a = R(0, Mathf.PI * 2);
            float r = R(100, 190);
            var path = Pick(small);
            bool rock = path.Contains("boulder") || path.Contains("Stones");
            Place(path, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), R(0, 360), rock ? R(1.5f, 5f) : R(1f, 2.5f), f, rock);
        }

        var grass = Group("Grama");
        string[] grassP = { "Vegetation/Grass_003", "Vegetation/Grass_008", "Vegetation/Meadow_Grass_01_Var1_Prefab",
                            "Vegetation/Meadow_Grass_01_Var2_Prefab", "Vegetation/Meadow_Grass_01_Var3_Prefab",
                            "Vegetation/Meadow_Grass_01_Var4_Prefab", "Vegetation/Meadow_Grass_01_Var5_Prefab",
                            "Vegetation/Meadow_Grass_01_Var6_Prefab", "Vegetation/PH_Plant_Perennials_a2_1x1x2_A_Prefab",
                            "Vegetation/PH_Plant_Perennials_a2_1x1x2_B_Prefab", "Vegetation/PH_Plant_Perennials_a2_1x1x2_C_Prefab",
                            "Vegetation/PH_Plant_Perennials_a4_1x1x0_PF" };
        for (int i = 0; i < 260; i++)
        {
            float a = R(0, Mathf.PI * 2);
            float r = R(94, 170);
            Place(Pick(grassP), new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), R(0, 360), R(0.8f, 1.6f), grass, false);
        }
    }

    static void BuildPerimeter()
    {
        var g = Group("Muralha");
        const float seg = 6f;
        for (float s = -Half; s < Half; s += seg)
        {
            float c = s + seg / 2;
            bool gate = Mathf.Abs(c) < 9;
            Place(Pick("Objects/ConcreteFence01_PBS", "Objects/ConcreteFence02_PBS"), new Vector3(c, 0, Half), 0, seg, g);
            Place(Pick("Objects/ConcreteFence01_PBS", "Objects/ConcreteFence02_PBS"), new Vector3(-Half, 0, c), 90, seg, g);
            Place(Pick("Objects/ConcreteFence01_PBS", "Objects/ConcreteFence02_PBS"), new Vector3(Half, 0, c), 90, seg, g);
            if (!gate) Place(Pick("Objects/ConcreteFence01_PBS", "Objects/ConcreteFence02_PBS"), new Vector3(c, 0, -Half), 0, seg, g);
        }

        // Cerca de arame do lado de fora
        var outer = Group("CercaExterna");
        for (float s = -Half - 6; s < Half + 6; s += 5)
        {
            if (Mathf.Abs(s) > 14) Place("Objects/Fence", new Vector3(s, 0, -Half - 6), 0, 5, outer);
            Place("Objects/Fence", new Vector3(s, 0, Half + 6), 0, 5, outer);
            Place("Objects/Fence", new Vector3(-Half - 6, 0, s), 90, 5, outer);
            Place("Objects/Fence", new Vector3(Half + 6, 0, s), 90, 5, outer);
        }

        // Torres de vigia nos cantos e no meio dos lados
        var towers = Group("TorresDeVigia");
        Vector3[] tp = { new Vector3(-Half + 4, 0, -Half + 4), new Vector3(Half - 4, 0, -Half + 4),
                         new Vector3(-Half + 4, 0, Half - 4), new Vector3(Half - 4, 0, Half - 4),
                         new Vector3(-Half + 4, 0, 0), new Vector3(Half - 4, 0, 0), new Vector3(0, 0, Half - 4) };
        for (int i = 0; i < tp.Length; i++)
        {
            Place(i % 2 == 0 ? "Scenary/Tower1" : "Scenary/Tower_003", tp[i], 45 * i, 12, towers, true, true);
            PointLight(tp[i] + Vector3.up * 13, new Color(1f, 0.9f, 0.7f), 25, 3, towers);
        }

        // Postes de luz ao longo do muro, por dentro
        var lights = Group("Iluminacao");
        for (float s = -Half + 15; s < Half - 10; s += 30)
        {
            Place("Scenary/LightPole Variant", new Vector3(s, 0, Half - 4), 180, 8, lights, true, true);
            Place("Scenary/LightPole Variant", new Vector3(-Half + 4, 0, s), 90, 8, lights, true, true);
            Place("Scenary/LightPole Variant", new Vector3(Half - 4, 0, s), -90, 8, lights, true, true);
        }
    }

    static void BuildGate()
    {
        var g = Group("PortaoPrincipal");
        float z = -Half;
        Place("Scenary/Tower_003", new Vector3(-12, 0, z), 0, 12, g, true, true);
        Place("Scenary/Tower_003", new Vector3(12, 0, z), 0, 12, g, true, true);
        Place("Objects/Barrier_004", new Vector3(0, 0, z - 2), 0, 8, g);
        Place("Objects/Door_003", new Vector3(0, 0, z + 1), 0, 9, g);
        Place("Objects/PhoneCabinet_PBS", new Vector3(-8, 0, z + 6), 90, 3, g, true, true);
        Place("Objects/Conditioner_002", new Vector3(-9.5f, 0, z + 4), 90, 1.2f, g);
        Place("Objects/Lamp1", new Vector3(8, 0, z + 4), 0, 4, g, true, true);

        // Obstáculos anti-veículo na estrada de acesso
        var block = Group("Bloqueios", g);
        for (int i = 0; i < 6; i++)
        {
            float zz = z - 12 - i * 9;
            Place("Objects/Hedgehog_001", new Vector3(i % 2 == 0 ? -6 : 6, 0, zz), R(0, 90), 2, block);
            Place(Pick("Objects/Barrier_006", "Objects/Barrier_007", "Objects/Barrier_008", "Objects/Barrier_009", "Objects/Barrier_015"),
                  new Vector3(i % 2 == 0 ? 4 : -4, 0, zz - 4), i % 2 == 0 ? 15 : -15, 4, block);
        }
        Place("Objects/DangerPyramid_PBS", new Vector3(-10, 0, z - 6), 0, 1.4f, block);
        Place("Objects/DangerPyramid_PBS", new Vector3(10, 0, z - 6), 0, 1.4f, block);
        Place("Objects/ConcreteBlock04_PBS", new Vector3(-14, 0, z - 10), 0, 2.5f, block);
        Place("Objects/ConcreteBlock05_PBS", new Vector3(14, 0, z - 10), 0, 2.5f, block);

        // Ninhos de metralhadora no portão
        MgNest(new Vector3(-16, 0, z + 8), 180, g);
        MgNest(new Vector3(16, 0, z + 8), 180, g);
    }

    static void MgNest(Vector3 pos, float facing, Transform parent)
    {
        var g = Group("NinhoMetralhadora", parent);
        var fwd = Quaternion.Euler(0, facing, 0) * Vector3.forward;
        var right = Quaternion.Euler(0, facing, 0) * Vector3.right;
        Place("Objects/Protection_001", pos + fwd * 2, facing, 4, g);
        Place("Objects/Protection_001", pos + fwd * 1 + right * 2.2f, facing + 60, 3, g);
        Place("Objects/Protection_001", pos + fwd * 1 - right * 2.2f, facing - 60, 3, g);
        Place(Pick("Objects/Machine_gun_004", "Objects/Machine_gun_005"), pos + fwd * 0.6f, facing, 1.8f, g);
        Place("Objects/Box_003", pos - fwd * 1.2f + right, R(0, 90), 0.8f, g);
    }

    static void BuildRoads()
    {
        var g = Group("Ruas");
        // Avenida principal (sul -> norte) e transversal (oeste -> leste)
        for (float z = -Half - 60; z <= Half - 10; z += 8)
            Place("Scenary/Pavement_PBS", new Vector3(0, 0.03f, z), 0, 8, g, false);
        for (float x = -Half + 10; x <= Half - 10; x += 8)
            if (Mathf.Abs(x) > 6) Place("Scenary/Pavement06_PBS", new Vector3(x, 0.03f, 0), 0, 8, g, false);

        // Postes nas ruas
        for (float z = -70; z <= 70; z += 20)
        {
            Place("Scenary/LampPost", new Vector3(6, 0, z), -90, 6, g, true, true);
            Place("Scenary/LampPost", new Vector3(-6, 0, z + 10), 90, 6, g, true, true);
            PointLight(new Vector3(6, 6, z), new Color(1f, 0.85f, 0.6f), 16, 2, g);
        }
    }

    static void BuildAirfield()
    {
        // Quadrante noroeste: hangares e helipontos
        var g = Group("Aerodromo");
        Place("Scenary/Hangar1", new Vector3(-65, 0, 62), 180, 30, g);
        Place("Scenary/Hangar2", new Vector3(-30, 0, 62), 180, 28, g);
        Place("Scenary/Hangar4", new Vector3(-65, 0, 28), 90, 26, g);

        for (int i = 0; i < 2; i++)
        {
            var c = new Vector3(-45 + i * 20, 0, 30);
            Place("Scenary/Pavement04_PBR", c + Vector3.up * 0.04f, 0, 14, g, false);
            Place("Objects/Helicopter_001", c, R(0, 360), 15, g);
            Place("Objects/Tire_PBS", c + new Vector3(8, 0, 6), 0, 1, g);
        }
        Place("Objects/Ventilation02_PBS", new Vector3(-80, 0, 45), 90, 3, g);
        Place("Objects/Generator_004", new Vector3(-48, 0, 48), 0, 3.5f, g);
        Place("Objects/Barrel_005", new Vector3(-20, 0, 50), 0, 1, g);
        for (int i = 0; i < 8; i++)
            Place(Pick("Objects/Barrel1", "Objects/Barrel2", "Objects/Barrel3", "Objects/Barrel4"),
                  new Vector3(-18 + (i % 4) * 1.2f, 0, 46 + (i / 4) * 1.2f), R(0, 360), 1, g);
        Place("Objects/Blade_001", new Vector3(-25, 0, 44), 30, 6, g);
        Place("Objects/Blade_002", new Vector3(-27, 0, 41), -20, 6, g);
    }

    static void BuildMotorPool()
    {
        // Quadrante nordeste: garagem, tanques e humvees
        var g = Group("Garagem");
        Place("Scenary/Garage1", new Vector3(55, 0, 65), 180, 26, g);
        Place("Scenary/Pavement04_PBR", new Vector3(50, 0.04f, 38), 0, 40, g, false);

        Place("Objects/Tank_006", new Vector3(35, 0, 40), 180, 9, g);
        Place("Objects/Tank_006", new Vector3(48, 0, 40), 180, 9, g);
        // Tanque desmontado na oficina
        var wreck = Group("TanqueEmManutencao", g);
        var wc = new Vector3(70, 0, 40);
        Place("Objects/Tank_tower_006", wc + new Vector3(0, 0, 0), 25, 4, wreck);
        Place("Objects/Tank_gun_006", wc + new Vector3(3, 0, 2), 70, 5, wreck);
        Place("Objects/Tank_006_L_Tread_001", wc + new Vector3(-3, 0, -3), 0, 7, wreck);
        Place("Objects/Tank_006_R_Tread_001", wc + new Vector3(3, 0, -4), 10, 7, wreck);
        string[] wheels = { "Objects/Tank_006_Wheel_L_001", "Objects/Tank_006_Wheel_L_002", "Objects/Tank_006_Wheel_L_003",
                            "Objects/Tank_006_Wheel_R_001", "Objects/Tank_006_Wheel_R_002", "Objects/Tank_006_Wheel_R_003" };
        for (int i = 0; i < wheels.Length; i++)
            Place(wheels[i], wc + new Vector3(-5 + i * 1.6f, 0, 4), R(0, 360), 1, wreck);

        for (int i = 0; i < 3; i++)
            Place("Objects/Hummer_003", new Vector3(30 + i * 8, 0, 24), 180, 5, g);
        Place("Objects/Wheel_001_L", new Vector3(62, 0, 28), 0, 1.1f, g);
        Place("Objects/Wheel_001_R", new Vector3(63.5f, 0, 28), 0, 1.1f, g);
        Place("Objects/Wheel_002_L", new Vector3(65, 0, 28), 0, 1.1f, g);
        Place("Objects/Wheel_002_R", new Vector3(66.5f, 0, 28), 0, 1.1f, g);
        Place("Objects/Tires_001", new Vector3(75, 0, 28), 0, 2, g);
        Place("Objects/Tire_001", new Vector3(77, 0, 30), 0, 1, g);
        Place("Objects/Table_002", new Vector3(78, 0, 50), 90, 2, g);
        Place("Objects/Generator_004", new Vector3(80, 0, 55), 90, 3.5f, g);
        Fx("FireTorch/" + FirstPrefabName("Assets/Effects/VFX/Prefabs/FireTorch"), new Vector3(80, 0.5f, 34), g);
    }

    static void BuildBarracks()
    {
        // Quadrante sudoeste: alojamentos e tendas
        var g = Group("Alojamentos");
        Place("Objects/Building01_PBS", new Vector3(-62, 0, -30), 90, 24, g);
        Place("Scenary/House", new Vector3(-30, 0, -28), 0, 14, g);
        for (int i = 0; i < 3; i++)
            Place("Scenary/Tent_002", new Vector3(-75 + i * 14, 0, -62), 0, 8, g);
        for (int i = 0; i < 3; i++)
            Place("Scenary/Tent_010", new Vector3(-75 + i * 14, 0, -48), 0, 8, g);
        Place("Objects/Toilet", new Vector3(-20, 0, -70), 0, 2.5f, g, true, true);
        Place("Objects/Toilet", new Vector3(-17, 0, -70), 0, 2.5f, g, true, true);
        Place("Objects/TrashCanBig_PBS", new Vector3(-24, 0, -66), 0, 1.6f, g);
        Place("Objects/TrashCanBig_PBS", new Vector3(-25.5f, 0, -66), 0, 1.6f, g);
        Place("Objects/Window01_PBS", new Vector3(-40, 0, -40), 0, 2, g);
        Place("Objects/Window02_PBS", new Vector3(-42.5f, 0, -40), 0, 2, g);
        Place("Objects/Sewer01_PBS", new Vector3(-12, 0.02f, -40), 0, 1.2f, g, false);
        Place("Objects/Statue01_PBS", new Vector3(-20, 0, -15), 45, 3, g, true, true);
        Place("Scenary/Column01_PBS", new Vector3(-26, 0, -15), 0, 4, g, true, true);
        Place("Scenary/Column02_PBS", new Vector3(-14, 0, -15), 0, 4, g, true, true);
        // Fogueira do acampamento
        Place("Objects/LogsPack", new Vector3(-50, 0, -75), 0, 1.6f, g);
        Fx("FireTorch/" + FirstPrefabName("Assets/Effects/VFX/Prefabs/FireTorch"), new Vector3(-50, 0.4f, -75), g);
        PointLight(new Vector3(-50, 1.5f, -75), new Color(1f, 0.55f, 0.2f), 10, 3, g);
        Place("Objects/Log-Axe", new Vector3(-47, 0, -77), 30, 1.2f, g);
    }

    static void BuildCommandCenter()
    {
        // Centro: QG com rádio e gerador
        var g = Group("QuartelGeneral");
        Place("Scenary/Radiostation_001", new Vector3(18, 0, 15), -90, 10, g);
        Place("Scenary/pf_build_big_storage_01", new Vector3(28, 0, -22), 0, 18, g);
        Place("Objects/Generator_004", new Vector3(14, 0, 24), 0, 3.5f, g);
        Place("Objects/Conditioner_002", new Vector3(24, 0, 24), 0, 1.2f, g);
        Place("Objects/MoldingStand_PBS", new Vector3(-12, 0, 12), 0, 2.5f, g);
        Place("Objects/Statue03_PBS", new Vector3(-14, 0, 18), 0, 3.5f, g, true, true);
        Place("Objects/Statue04_PBS", new Vector3(-10, 0, 18), 0, 3.5f, g, true, true);
        Place("Objects/Statue03_broken_PBS", new Vector3(-18, 0, 22), 20, 3.5f, g, true, true);

        // Bandeira/estátua no cruzamento
        Place("Objects/Statue01_PBS", new Vector3(0, 0, 0), 180, 3.5f, g, true, true);
        MgNest(new Vector3(10, 0, -8), 180, g);
        MgNest(new Vector3(-10, 0, 8), 0, g);
    }

    static void BuildContainerYard()
    {
        // Quadrante sudeste: pátio de contêineres (ótimo pra tiroteio)
        var g = Group("PatioConteineres");
        string[] c = { "Objects/Container1", "Objects/Container2", "Objects/Container3", "Objects/Container4" };
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                if ((row + col) % 3 == 0) continue; // corredores
                var pos = new Vector3(30 + col * 13, 0, -35 - row * 11);
                float rot = R(-6, 6) + (row % 2 == 0 ? 0 : 90);
                var low = Place(c[(row + col) % 4], pos, rot, 12, g);
                if (low && _rng.NextDouble() < 0.35)
                {
                    float top = GetBounds(low).max.y;
                    Place(c[(row + col + 1) % 4], pos + Vector3.up * top, rot + R(-4, 4), 12, g);
                }
            }
        for (int i = 0; i < 25; i++)
            Place(Pick("Objects/Box_003", "Objects/Box_005", "Objects/Box_022"),
                  new Vector3(R(25, 85), 0, R(-80, -28)), R(0, 360), R(0.8f, 1.6f), g);
        for (int i = 0; i < 6; i++)
            Place(Pick("Objects/Block1", "Objects/Block2"), new Vector3(R(25, 85), 0, R(-80, -28)), R(0, 360), 2.5f, g);
    }

    static void BuildShootingRange()
    {
        // Faixa leste: estande de tiro
        var g = Group("EstandeDeTiro");
        float z0 = 8;
        for (int i = 0; i < 6; i++)
        {
            Place("Objects/Target_001", new Vector3(80, 0, z0 + i * 4), -90, 1.8f, g, true, true);
            Place("Objects/Target_002", new Vector3(68, 0, z0 + i * 4 + 2), -90, 1.8f, g, true, true);
        }
        for (int i = 0; i < 4; i++)
            Place("Objects/Table_002", new Vector3(45, 0, z0 + i * 5), 90, 2, g);
        Place("Objects/Tile", new Vector3(45, 0.02f, z0 + 8), 0, 6, g, false);
        Place("Objects/Labyrinth_PBS", new Vector3(58, 0, -8), 0, 14, g);
    }

    static void BuildArtillery()
    {
        var g = Group("Artilharia");
        Vector3[] spots = { new Vector3(-75, 0, -5), new Vector3(-75, 0, 8), new Vector3(75, 0, -18) };
        foreach (var s in spots)
        {
            Place("Objects/Mortar_001", s, R(0, 360), 2, g);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * 360;
                Place("Objects/Protection_001", s + Quaternion.Euler(0, a, 0) * Vector3.forward * 3.5f, a, 3, g);
            }
            Place("Objects/Box_022", s + new Vector3(1.5f, 0, -1.5f), 0, 1, g);
        }
    }

    static void BuildTrainingCourse()
    {
        // Pista de obstáculos entre alojamentos e portão
        var g = Group("PistaDeObstaculos");
        Place("Objects/PlaygroundStairs01_PBS", new Vector3(-40, 0, -80), 0, 5, g);
        Place("Objects/PlaygroundStairs02_PBS", new Vector3(-32, 0, -80), 0, 5, g);
        Place("Objects/Swing_PBS", new Vector3(-62, 0, -82), 0, 4, g);
        Place("Objects/Sandbox_PBS", new Vector3(-56, 0, -82), 0, 4, g, false);
        for (int i = 0; i < 5; i++)
            Place("Objects/Tire_PBS", new Vector3(-26 + (i % 2) * 1.2f, 0, -78 + i * 1.2f), 0, 1, g);
        Place("Objects/Debris03_PBS", new Vector3(-28, 0, -55), 0, 4, g);
    }

    static void BuildOldOutpost()
    {
        // Fora do muro, a leste: ruínas de um vilarejo antigo (posto avançado inimigo)
        var g = Group("RuinasDoVilarejo");
        var c = new Vector3(150, 0, 20);
        Place("Scenary/pf_build_gate_01", c + new Vector3(-28, 0, 0), 90, 10, g);
        Place("Scenary/pf_build_tower_01", c + new Vector3(-22, 0, 18), 0, 7, g, true, true);
        Place("Scenary/pf_build_tower_01", c + new Vector3(-22, 0, -18), 0, 7, g, true, true);
        for (int i = -3; i <= 3; i++)
            if (i != 0) Place(i % 2 == 0 ? "Scenary/pf_build_wall_panel_01" : "Scenary/pf_build_wall_panel_01_low",
                               c + new Vector3(-28, 0, i * 7), 90, 7, g);
        Place("Scenary/pf_build_wall_corner_01", c + new Vector3(-28, 0, 26), 0, 4, g);
        Place("Scenary/pf_build_wall_corner_01_low", c + new Vector3(-28, 0, -26), 0, 4, g);

        string[] houses = { "Scenary/pf_build_barracks_01", "Scenary/pf_build_barracks_single_01", "Scenary/pf_build_bighouse_01",
                            "Scenary/pf_build_bighouse_02", "Scenary/pf_build_blacksmith_01", "Scenary/pf_build_small_house_01",
                            "Scenary/pf_build_small_house_straw_roof_01", "Scenary/pf_build_small_house_tall_roof_01",
                            "Scenary/pf_build_storage_01", "Scenary/pf_build_barracks_01_low", "Scenary/pf_build_small_house_01_low" };
        for (int i = 0; i < houses.Length; i++)
        {
            float a = i / (float)houses.Length * 300 - 150;
            var pos = c + Quaternion.Euler(0, a, 0) * Vector3.right * R(14, 24);
            pos.x = Mathf.Max(pos.x, c.x - 18);
            Place(houses[i], pos, a + 180, R(9, 14), g);
        }
        Place("Scenary/pf_build_crane_01", c + new Vector3(12, 0, -14), 30, 10, g, true, true);
        Place("Scenary/pf_build_dragonhead_01", c + new Vector3(0, 0, 0), 0, 4, g, true, true);

        var props = Group("Objetos", g);
        string[] p = { "Objects/pf_barrel_01", "Objects/pf_barrel_fish_01", "Objects/pf_barrels_01", "Objects/pf_barrels_02",
                       "Objects/pf_bucket_01", "Objects/pf_buckets_01", "Objects/pf_fish_01", "Objects/pf_fish_stick_01",
                       "Objects/pf_halberd_01", "Objects/pf_logpile_01", "Objects/pf_pillar_03", "Objects/pf_pillar_04",
                       "Objects/pf_pillar_05", "Objects/pf_pillar_06", "Objects/pf_plankpile_01", "Objects/pf_plankpile_02",
                       "Objects/pf_plankpile_03", "Objects/pf_scaffold_01", "Objects/pf_shed_01", "Objects/pf_shed_02",
                       "Objects/pf_shield_01", "Objects/pf_shield_02", "Objects/pf_shield_03", "Objects/pf_shovel_01",
                       "Objects/pf_skull_01", "Objects/pf_skull_02", "Objects/pf_skull_stick_01", "Objects/pf_sword_01",
                       "Objects/pf_wall_logs_04", "Objects/HalfLogs" };
        float[] sz = { 1, 1, 2, 2, 0.5f, 1, 0.6f, 1.5f, 2.2f, 3, 3, 3, 3, 3, 3, 3, 3, 5, 5, 5, 1, 1, 1, 1.4f, 0.4f, 0.4f, 2, 1.1f, 5, 3 };
        for (int i = 0; i < p.Length; i++)
        {
            var pos = c + new Vector3(R(-15, 20), 0, R(-22, 22));
            string path = p[i] == "Objects/HalfLogs" ? "Scenary/HalfLogs" : p[i];
            Place(path, pos, R(0, 360), sz[i], props);
        }
        for (int i = 0; i < 6; i++)
            Place("Objects/pf_plankpath_01", c + new Vector3(-30 - i * 3, 0.02f, 0), 90, 3, props, false);
        Place("Objects/pf_fence_01", c + new Vector3(10, 0, 22), 0, 4, props);
        Place("Objects/pf_fence_01_double", c + new Vector3(16, 0, 22), 0, 6, props);
        Place("Objects/pf_fence_01_tripple", c + new Vector3(22, 0, 18), 90, 8, props);
        Place("Objects/pf_fence_02", c + new Vector3(10, 0, -22), 0, 4, props);
        Place("Objects/pf_fence_02_double", c + new Vector3(16, 0, -22), 0, 6, props);
        Place("Objects/pf_fence_02_quad", c + new Vector3(22, 0, -16), 90, 10, props);

        // Tochas acesas
        for (int i = 0; i < 6; i++)
        {
            var tpos = c + new Vector3(-26, 0, -15 + i * 6);
            Place(i % 2 == 0 ? "Objects/pf_torch_fire_01" : "Objects/pf_torch_stick_01", tpos, 0, 2, props, false, true);
            PointLight(tpos + Vector3.up * 2.2f, new Color(1f, 0.55f, 0.2f), 9, 2.5f, props);
        }
        // Monumentos de pedra
        Place("Vegetation/pf_menhir_01", c + new Vector3(30, 0, 4), 0, 5, g, true, true);
        Place("Vegetation/pf_menhir_02", c + new Vector3(30, 0, -4), 0, 5, g, true, true);
        Place("Vegetation/pf_rune_01", c + new Vector3(34, 0, 0), -90, 3, g, true, true);
        Fx("Smoke/" + FirstPrefabName("Assets/Effects/VFX/Prefabs/Smoke"), c + new Vector3(5, 0, 8), g);
    }

    static void BuildLake()
    {
        // Lago a oeste, fora do muro, com a água URP e barcos
        var g = Group("Lago");
        var c = new Vector3(-150, 0, -40);

        // cava o lago: buraco no chão não dá com Plane, então a água fica acima e as margens são pedras
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Water/WaterURP.mat");
        if (mat != null)
        {
            var w = new GameObject("Agua");
            w.transform.SetParent(g, false);
            w.transform.position = c + Vector3.up * 0.35f;
            w.AddComponent<MeshFilter>();
            w.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var ws = w.AddComponent<WaterSurface>();
            ws.size = new Vector2(70, 60);
            ws.resolution = 120;
        }
        else _missing.Add("Water/WaterURP.mat");

        for (int i = 0; i < 26; i++)
        {
            float a = i / 26f * Mathf.PI * 2;
            var pos = c + new Vector3(Mathf.Cos(a) * 36, 0, Mathf.Sin(a) * 31);
            Place(Pick("Vegetation/pf_boulder_01", "Vegetation/pf_boulder_01_150", "Vegetation/pf_boulder_02_025", "Vegetation/Stones02_PBS"),
                  pos, R(0, 360), R(3, 6), g);
        }
        Place("Scenary/pf_build_boat_01", c + new Vector3(-8, 0.2f, 6), 30, 10, g);
        Place("Scenary/pf_build_boat_02", c + new Vector3(10, 0.2f, -8), -60, 8, g);
        Place("Scenary/pf_build_boat_01_low", c + new Vector3(18, 0.2f, 14), 120, 8, g);
        Place("Scenary/pf_build_boat_02_low", c + new Vector3(-20, 0.2f, -14), 200, 7, g);
        for (int i = 0; i < 5; i++)
            Place("Objects/pf_plankpath_01", c + new Vector3(32 - i * 3, 0.4f, 0), 90, 3, g, false);
        Place("Vegetation/Cactus_001", c + new Vector3(40, 0, 20), 0, 2, g, false);
        Place("Vegetation/Cactus_002", c + new Vector3(42, 0, 16), 0, 2, g, false);
    }

    static void BuildWinterCamp()
    {
        // Ao norte, depois das montanhas próximas: acampamento de inverno (assets de neve)
        var g = Group("AcampamentoNeve");
        var c = new Vector3(0, 0, 150);
        Place("Scenary/LogHouse_01_Snow", c + new Vector3(-20, 0, 0), 180, 10, g);
        Place("Scenary/LogHouse_02_Snow", c + new Vector3(0, 0, 8), 180, 10, g);
        Place("Scenary/LogHouse_03_Snow", c + new Vector3(20, 0, 0), 180, 10, g);
        Place("Scenary/LogHouse_01 Variant", c + new Vector3(-30, 0, -18), 120, 9, g);
        Place("Scenary/LogHouse_02 Variant", c + new Vector3(30, 0, -18), -120, 9, g);
        Place("Scenary/LogHouse_03 Variant", c + new Vector3(0, 0, -25), 0, 9, g);
        Place("Scenary/LightPole_Snow", c + new Vector3(-8, 0, -8), 0, 7, g, true, true);
        Place("Scenary/LightPole_Snow", c + new Vector3(8, 0, -8), 0, 7, g, true, true);
        Place("Objects/SnowMan", c + new Vector3(0, 0, -6), 180, 2, g, true, true);
        for (int i = 0; i < 12; i++)
            Place(Pick("Vegetation/PinesTree_01_Snow", "Vegetation/PinesTree_02_Snow", "Vegetation/PinesTree_03_Snow"),
                  c + new Vector3(R(-45, 45), 0, R(15, 40)), R(0, 360), R(10, 15), g, true, true);

        // Pack de inverno (ThirdParty) — usa o que existir
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ThirdParty/FinottiGames/LowPoly_WinterPack/Environment" }))
            Place(AssetDatabase.GUIDToAssetPath(guid), c + new Vector3(R(-30, 30), 0, R(-15, 15)), R(0, 360), 4, g);

        // Trilha até lá
        for (float z = Half + 6; z < c.z - 25; z += 8)
            Place("Scenary/Pavement_PBS", new Vector3(0, 0.03f, z), 0, 8, g, false);

        // Det kit (detalhes det_K_*) espalhados no acampamento
        for (int i = 0; i <= 23; i++)
            Place("Objects/det_K_" + i, c + new Vector3(R(-35, 35), 0, R(-30, 5)), R(0, 360), R(0.6f, 2f), g);
    }

    static void BuildScatter()
    {
        // Barris, caixas e sacos espalhados para dar vida e cobertura em combate
        var g = Group("Coberturas");
        string[] cover = { "Objects/Barrel1", "Objects/Barrel2", "Objects/Barrel3", "Objects/Barrel4", "Objects/Box_003",
                           "Objects/Box_005", "Objects/Box_022", "Objects/Protection_001", "Objects/ConcreteBlock04_PBS",
                           "Objects/ConcreteBlock05_PBS", "Objects/Tires_001", "Objects/Block1", "Objects/Block2" };
        for (int i = 0; i < 70; i++)
        {
            var pos = new Vector3(R(-Half + 8, Half - 8), 0, R(-Half + 8, Half - 8));
            if (Mathf.Abs(pos.x) < 7 || Mathf.Abs(pos.z) < 5) continue; // deixa as ruas livres
            var path = Pick(cover);
            float s = path.Contains("Protection") || path.Contains("Concrete") ? 3 : path.Contains("Block") ? 2.5f : 1.1f;
            Place(path, pos, R(0, 360), s, g);
        }
        // Destroços com fumaça (área de explosão recente)
        var d = new Vector3(40, 0, 8);
        Place("Objects/Debris03_PBS", d, 0, 5, g);
        Place("Objects/Hummer_003", d + new Vector3(3, 0, 2), 140, 5, g);
        Fx("Smoke/" + FirstPrefabName("Assets/Effects/VFX/Prefabs/Smoke"), d + Vector3.up, g);
        Fx("FireTorch/" + FirstPrefabName("Assets/Effects/VFX/Prefabs/FireTorch"), d + new Vector3(3, 1, 2), g);
        PointLight(d + new Vector3(3, 2, 2), new Color(1f, 0.5f, 0.15f), 12, 3, g);

    }

    static string FirstPrefabName(string folder)
    {
        var guid = AssetDatabase.FindAssets("t:Prefab", new[] { folder }).FirstOrDefault();
        return guid == null ? "_" : System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
    }

    // =====================================================================
    // Inimigos e player
    // =====================================================================

    static void PlaceEnemies()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Enemy/Enemy.prefab");
        if (prefab == null) { _missing.Add("Enemy/Enemy"); return; }
        var g = new GameObject("Inimigos").transform;

        // (posição, para onde olha)
        var spots = new List<(Vector3, float)>
        {
            // Portão
            (new Vector3(-16, 0, -Half + 6), 180), (new Vector3(16, 0, -Half + 6), 180), (new Vector3(0, 0, -Half + 10), 180),
            // Torres / muro
            (new Vector3(-Half + 8, 0, -Half + 8), 225), (new Vector3(Half - 8, 0, -Half + 8), 135),
            (new Vector3(-Half + 8, 0, Half - 8), 315), (new Vector3(Half - 8, 0, Half - 8), 45),
            // Aeródromo
            (new Vector3(-45, 0, 40), 180), (new Vector3(-25, 0, 30), 160), (new Vector3(-60, 0, 45), 200),
            // Garagem
            (new Vector3(40, 0, 32), 180), (new Vector3(60, 0, 50), 200), (new Vector3(72, 0, 30), 220),
            // Alojamentos
            (new Vector3(-45, 0, -55), 180), (new Vector3(-65, 0, -40), 150), (new Vector3(-30, 0, -40), 200),
            // QG
            (new Vector3(10, 0, -12), 180), (new Vector3(-10, 0, 12), 0), (new Vector3(20, 0, 8), 180),
            // Contêineres
            (new Vector3(36, 0, -42), 200), (new Vector3(55, 0, -55), 220), (new Vector3(70, 0, -70), 180), (new Vector3(45, 0, -75), 160),
            // Estande de tiro
            (new Vector3(50, 0, 12), 270),
            // Artilharia
            (new Vector3(-72, 0, 2), 90),
            // Ruínas (posto avançado)
            (new Vector3(130, 0, 20), 270), (new Vector3(140, 0, 35), 270), (new Vector3(145, 0, 5), 270),
            // Lago
            (new Vector3(-115, 0, -40), 90),
            // Acampamento de neve
            (new Vector3(-10, 0, 140), 180), (new Vector3(12, 0, 135), 180),
        };

        int n = 0;
        foreach (var (pos, rot) in spots)
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
            e.name = "Enemy_" + (++n).ToString("00");
            e.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rot, 0));
            var enemy = e.GetComponent<Enemy>();
            if (enemy && _player)
            {
                var so = new SerializedObject(enemy);
                var prop = so.FindProperty("player");
                if (prop != null) { prop.objectReferenceValue = _player; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }
    }

    static void PlacePlayer()
    {
        if (_player == null) return;
        // Começa na estrada, fora do portão, olhando para a base
        _player.position = new Vector3(0, 1.2f, -Half - 55);
        _player.rotation = Quaternion.identity;
    }

    static void BakeNavMesh()
    {
        var surfaces = Object.FindObjectsOfType<NavMeshSurface>(true);
        if (surfaces.Length == 0)
        {
            var go = new GameObject("Navmesh");
            surfaces = new[] { go.AddComponent<NavMeshSurface>() };
        }
        foreach (var s in surfaces)
        {
            s.collectObjects = CollectObjects.All;
            s.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            s.navMeshData = null; // não sobrescrever o NavMesh da cena original
            s.BuildNavMesh();
            if (s.navMeshData != null)
            {
                AssetDatabase.DeleteAsset("Assets/Scenes/IA/BaseMilitar_NavMesh.asset");
                AssetDatabase.CreateAsset(s.navMeshData, "Assets/Scenes/IA/BaseMilitar_NavMesh.asset");
            }
        }
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == TargetScene)) return;
        list.Add(new EditorBuildSettingsScene(TargetScene, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
