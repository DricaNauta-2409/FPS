using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Menu: Tools > Gerar Menu, Vitória e Derrota
// Cria em Assets/Scenes/IA/: Menu_IA, Vitoria_IA e Derrota_IA, cada uma com um cenário 3D
// montado com os prefabs do projeto (câmera girando devagar) e a interface por cima.
public static class MenuScenesBuilder
{
    const string Folder = "Assets/Scenes/IA";
    const string P = "Assets/Prefabs/";

    static readonly Color Olive = new Color(0.33f, 0.38f, 0.2f, 0.95f);
    static readonly Color Dark = new Color(0.06f, 0.07f, 0.05f, 0.85f);
    static readonly Color Sand = new Color(0.93f, 0.86f, 0.65f);

    [MenuItem("Tools/Gerar Menu, Vitória e Derrota")]
    static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Scenes", "IA");

        BuildMenu();
        BuildResult(true);
        BuildResult(false);

        AddToBuild(Folder + "/Menu_IA.unity", first: true);
        AddToBuild(Folder + "/Vitoria_IA.unity");
        AddToBuild(Folder + "/Derrota_IA.unity");

        EditorSceneManager.OpenScene(Folder + "/Menu_IA.unity");
        EditorUtility.DisplayDialog("Menus", "Cenas criadas em " + Folder + " e adicionadas ao Build Settings (Menu_IA primeiro).", "OK");
    }

    // =====================================================================
    // Cenas
    // =====================================================================

    static void BuildMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Environment(new Color(0.55f, 0.6f, 0.62f), new Color(1f, 0.92f, 0.8f), 1.1f, new Vector3(35, -40, 0), 0.012f);

        // Cenário: posto avançado com tanque, helicóptero e contêineres
        var set = new GameObject("Cenario").transform;
        Ground(set, new Color(0.35f, 0.36f, 0.27f));
        Place("Objects/Tank_006", new Vector3(0, 0, 0), 150, 9, set);
        Place("Objects/Helicopter_001", new Vector3(-16, 0, 12), 40, 15, set);
        Place("Objects/Container1", new Vector3(14, 0, 10), 80, 12, set);
        Place("Objects/Container3", new Vector3(16, 0, -4), 95, 12, set);
        Place("Objects/Hummer_003", new Vector3(8, 0, -12), 210, 5, set);
        Place("Scenary/Tower_003", new Vector3(-12, 0, -14), 0, 12, set, true);
        Place("Scenary/Tent_002", new Vector3(-22, 0, -4), 60, 8, set);
        for (int i = 0; i < 6; i++)
            Place("Objects/Protection_001", new Vector3(-4 + i * 2.6f, 0, -6), 0, 3, set);
        Place("Objects/Barrel1", new Vector3(6, 0, 4), 0, 1, set);
        Place("Objects/Barrel2", new Vector3(7, 0, 4.8f), 0, 1, set);
        Place("Objects/Box_022", new Vector3(5, 0, 6), 20, 1.2f, set);
        Place("Scenary/LightPole Variant", new Vector3(10, 0, 2), 0, 8, set, true);
        Soldiers(set, new Vector3(3, 0, -3), 3);
        Trees(set, 40);
        Orbit(Vector3.zero, 24, 6, 3);
        Music("Assets/Audio/2. Winds of Valor.wav", 0.5f);

        // UI
        var canvas = Canvas(out var actions);
        var side = Panel(canvas, "PainelLateral", new Vector2(0, 0), new Vector2(0.38f, 1), Dark);
        Stripe(side, Olive);

        Text(side, "Titulo", "OPERAÇÃO\nTEMPESTADE", 92, Sand, new Vector2(0.08f, 0.62f), new Vector2(0.95f, 0.9f), FontStyles.Bold);
        Text(side, "Subtitulo", "Invada a base militar e elimine todos os inimigos.", 30, new Color(0.85f, 0.85f, 0.8f),
             new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.62f), FontStyles.Italic);

        Button(side, "Jogar", "JOGAR", new Vector2(0.08f, 0.40f), actions.Play);
        var creditsBtn = Button(side, "Creditos", "CRÉDITOS", new Vector2(0.08f, 0.30f), actions.ToggleCredits);
        Button(side, "Sair", "SAIR", new Vector2(0.08f, 0.20f), actions.Quit);

        // Painel de créditos
        var credits = Panel(canvas, "PainelCreditos", new Vector2(0.45f, 0.2f), new Vector2(0.92f, 0.8f), Dark);
        Stripe(credits, Olive);
        Text(credits, "TituloCreditos", "CRÉDITOS", 60, Sand, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.95f), FontStyles.Bold);
        Text(credits, "TextoCreditos",
             "Desenvolvimento: S4LeV\nAssets: Unity Asset Store\nAnimações: Kevin Iglesias\nEfeitos e áudio: packs do projeto",
             32, Color.white, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f), FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Button(credits, "Fechar", "FECHAR", new Vector2(0.08f, 0.06f), actions.ToggleCredits);
        credits.gameObject.SetActive(false);
        actions.creditsPanel = credits.gameObject;

        Text(canvas, "Rodape", "v1.0", 22, new Color(1, 1, 1, 0.5f), new Vector2(0.9f, 0.01f), new Vector2(0.99f, 0.05f),
             FontStyles.Normal, TextAlignmentOptions.BottomRight);

        Select(creditsBtn.transform.parent.Find("Jogar")?.gameObject);
        EditorSceneManager.SaveScene(scene, Folder + "/Menu_IA.unity");
    }

    static void BuildResult(bool win)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var set = new GameObject("Cenario").transform;

        if (win)
        {
            // Pôr do sol dourado, helicóptero de extração, confete
            Environment(new Color(0.9f, 0.7f, 0.5f), new Color(1f, 0.75f, 0.45f), 1.3f, new Vector3(12, -60, 0), 0.008f);
            Ground(set, new Color(0.4f, 0.38f, 0.28f));
            Place("Objects/Helicopter_001", new Vector3(0, 0, 4), 200, 15, set);
            Place("Scenary/Pavement04_PBR", new Vector3(0, 0.03f, 4), 0, 16, set, false);
            Place("Objects/Hummer_003", new Vector3(-12, 0, -4), 120, 5, set);
            Place("Objects/Tank_006", new Vector3(14, 0, -2), 230, 9, set);
            Place("Objects/Statue01_PBS", new Vector3(0, 0, -10), 180, 3.5f, set, true);
            Soldiers(set, new Vector3(0, 0, -5), 4);
            Fx("Confetti", new Vector3(-4, 3, -6), set);
            Fx("Confetti", new Vector3(4, 3, -6), set);
            Fx("LvUp", new Vector3(0, 0, -8), set);
            Trees(set, 30);
            Music("Assets/Audio/Cosmic Reveal.wav", 0.6f);
        }
        else
        {
            // Noite, fumaça, veículos destruídos e fogo
            Environment(new Color(0.25f, 0.18f, 0.18f), new Color(0.9f, 0.4f, 0.3f), 0.35f, new Vector3(8, 140, 0), 0.03f);
            Ground(set, new Color(0.18f, 0.17f, 0.15f));
            var tank = Place("Objects/Tank_006", new Vector3(0, 0, 0), 160, 9, set);
            if (tank) tank.transform.rotation *= Quaternion.Euler(0, 0, 8);
            Place("Objects/Tank_tower_006", new Vector3(6, 0, 3), 70, 4, set);
            Place("Objects/Hummer_003", new Vector3(-10, 0, 4), 30, 5, set);
            Place("Objects/Debris03_PBS", new Vector3(-4, 0, -6), 0, 5, set);
            Place("Objects/Debris03_PBS", new Vector3(9, 0, -5), 90, 4, set);
            Place("Objects/Statue03_broken_PBS", new Vector3(-6, 0, -10), 30, 3.5f, set, true);
            Place("Objects/Hedgehog_001", new Vector3(5, 0, -10), 20, 2, set);
            Place("Objects/Hedgehog_001", new Vector3(-12, 0, -6), 60, 2, set);
            Fx("Smoke", new Vector3(0, 1, 0), set);
            Fx("Smoke", new Vector3(-10, 1, 4), set);
            Fx("FireTorch", new Vector3(1, 1.5f, 1), set);
            Fx("FireTorch", new Vector3(-9, 1, 4), set);
            Fx("Explosions", new Vector3(12, 0, 8), set);
            FireLight(new Vector3(1, 3, 1), set);
            FireLight(new Vector3(-9, 2.5f, 4), set);
            Trees(set, 25);
            Music("Assets/Audio/1. Moonspire.wav", 0.5f);
        }
        Orbit(Vector3.zero, win ? 20 : 17, win ? 5 : 4, win ? 5 : 2.5f);

        var canvas = Canvas(out var actions);
        var vignette = Panel(canvas, "Vinheta", Vector2.zero, Vector2.one,
            win ? new Color(0.15f, 0.12f, 0.02f, 0.25f) : new Color(0.25f, 0f, 0f, 0.35f));
        vignette.GetComponent<Image>().raycastTarget = false;

        var box = Panel(canvas, "Painel", new Vector2(0.3f, 0.18f), new Vector2(0.7f, 0.82f), Dark);
        Stripe(box, win ? new Color(0.85f, 0.65f, 0.15f) : new Color(0.7f, 0.1f, 0.08f), top: true);

        Text(box, "Titulo", win ? "MISSÃO\nCUMPRIDA" : "MISSÃO\nFRACASSADA", 96,
             win ? new Color(1f, 0.82f, 0.3f) : new Color(0.95f, 0.25f, 0.2f),
             new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.93f), FontStyles.Bold, TextAlignmentOptions.Center);
        Text(box, "Subtitulo", win ? "A base foi tomada. Todos os inimigos foram eliminados." : "Você foi abatido em combate.",
             32, Color.white, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.54f), FontStyles.Italic, TextAlignmentOptions.Center);

        var again = Button(box, "JogarDeNovo", win ? "JOGAR DE NOVO" : "TENTAR DE NOVO", new Vector2(0.2f, 0.24f), actions.PlayAgain, 0.6f);
        Button(box, "Menu", "MENU PRINCIPAL", new Vector2(0.2f, 0.10f), actions.Menu, 0.6f);
        Select(again);

        EditorSceneManager.SaveScene(scene, Folder + (win ? "/Vitoria_IA.unity" : "/Derrota_IA.unity"));
    }

    // =====================================================================
    // Cenário
    // =====================================================================

    static void Environment(Color ambient, Color sun, float intensity, Vector3 sunRot, float fog)
    {
        var lightGo = new GameObject("Directional Light");
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = sun;
        l.intensity = intensity;
        l.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(sunRot.x, sunRot.y, 0);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient * 0.6f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fog;
        RenderSettings.fogColor = ambient;
        RenderSettings.sun = l;

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ambient;
        cam.fieldOfView = 50;
        camGo.AddComponent<AudioListener>();
    }

    static void Orbit(Vector3 center, float radius, float height, float speed)
    {
        var o = Camera.main.gameObject.AddComponent<SlowOrbit>();
        o.center = center; o.radius = radius; o.height = height; o.speed = speed;
        o.transform.position = center + new Vector3(0, height, -radius);
        o.transform.LookAt(center + Vector3.up * 2);
    }

    static void Ground(Transform parent, Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Chao";
        g.transform.SetParent(parent, false);
        g.transform.localScale = new Vector3(20, 1, 20);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", c);
        mat.SetFloat("_Smoothness", 0.05f);
        string path = Folder + "/Chao_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void Trees(Transform parent, int count)
    {
        string[] t = { "Vegetation/PineTree", "Vegetation/PinesTree_01 Variant", "Vegetation/PinesTree_02", "Vegetation/PinesTree_03" };
        var rng = new System.Random(count);
        for (int i = 0; i < count; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2, r = 35 + (float)rng.NextDouble() * 40;
            Place(t[i % t.Length], new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), a * 57f, 10 + (float)rng.NextDouble() * 6, parent, true);
        }
    }

    static void Soldiers(Transform parent, Vector3 pos, int count)
    {
        // Soldados de vitrine (do pack de animações do Kevin Iglesias), sem IA
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/AnimationsPackage/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Soldier Animations/Prefabs" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/Weapons/")).ToArray();
        for (int i = 0; i < count && guids.Length > 0; i++)
            Place(guids[i % guids.Length], pos + new Vector3((i - (count - 1) / 2f) * 1.6f, 0, (i % 2) * 0.8f), 180 + (i - 1) * 12, 1.8f, parent, true);
    }

    static GameObject Place(string path, Vector3 pos, float rotY, float size, Transform parent, bool fitHeight = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + path + ".prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { Debug.LogWarning("Prefab não encontrado: " + path); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var b0 = Bounds(go);
        float dim = fitHeight ? b0.size.y : Mathf.Max(b0.size.x, b0.size.z);
        if (dim > 0.0001f) go.transform.localScale *= size / dim;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        var b = Bounds(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        return go;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Fx(string folder, Vector3 pos, Transform parent)
    {
        var guid = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Effects/VFX/Prefabs/" + folder }).FirstOrDefault();
        if (guid == null) { Debug.LogWarning("Efeito não encontrado: " + folder); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)), parent);
        go.transform.position = pos;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
        }
    }

    static void FireLight(Vector3 pos, Transform parent)
    {
        var go = new GameObject("LuzDoFogo");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.45f, 0.15f);
        l.range = 14;
        l.intensity = 4;
    }

    static void Music(string path, float volume)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) return;
        var a = new GameObject("Musica").AddComponent<AudioSource>();
        a.clip = clip; a.loop = true; a.playOnAwake = true; a.volume = volume; a.spatialBlend = 0;
    }

    // =====================================================================
    // UI
    // =====================================================================

    static RectTransform Canvas(out MenuActions actions)
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        actions = go.AddComponent<MenuActions>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        return (RectTransform)go.transform;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Color c)
    {
        var rt = Rect(parent, name, min, max);
        rt.gameObject.AddComponent<Image>().color = c;
        return rt;
    }

    static void Stripe(Transform panel, Color c, bool top = false)
    {
        var s = top ? Rect(panel, "Faixa", new Vector2(0, 0.985f), Vector2.one)
                    : Rect(panel, "Faixa", new Vector2(0.985f, 0), Vector2.one);
        var img = s.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color c, Vector2 min, Vector2 max,
                                FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var rt = Rect(parent, name, min, max);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = c;
        t.fontStyle = style;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.characterSpacing = style.HasFlag(FontStyles.Bold) ? 4 : 0;
        return t;
    }

    static GameObject Button(Transform parent, string name, string label, Vector2 anchor, UnityAction action, float width = 0.8f)
    {
        var rt = Rect(parent, name, anchor, new Vector2(anchor.x + width, anchor.y + 0.08f));
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors;
        cb.normalColor = Olive;
        cb.highlightedColor = new Color(0.5f, 0.58f, 0.3f);
        cb.selectedColor = new Color(0.5f, 0.58f, 0.3f);
        cb.pressedColor = new Color(0.22f, 0.26f, 0.12f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        UnityEventTools.AddPersistentListener(b.onClick, action);

        var t = Text(rt, "Texto", label, 38, Sand, Vector2.zero, Vector2.one, FontStyles.Bold, TextAlignmentOptions.Center);
        t.characterSpacing = 6;
        return rt.gameObject;
    }

    static void Select(GameObject go)
    {
        var es = Object.FindObjectOfType<EventSystem>();
        if (es && go) es.firstSelectedGameObject = go;
    }

    static void AddToBuild(string path, bool first = false)
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        var entry = new EditorBuildSettingsScene(path, true);
        if (first) list.Insert(0, entry); else list.Add(entry);
        EditorBuildSettings.scenes = list.ToArray();
    }
}
