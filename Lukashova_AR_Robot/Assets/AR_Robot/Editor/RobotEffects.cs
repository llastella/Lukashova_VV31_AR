// КП6 — ефекти Particle System для танцюючого робота: конфеті та іскри «танцполу».
// Меню AR Robot > 6 Add Effects: створює матеріали й додає обидва ефекти в префаб Robot.
using UnityEditor;
using UnityEngine;

public static class RobotEffects
{
    const string Fx = RobotSetup.Root + "/Effects";
    const string PrefabPath = RobotSetup.Root + "/Prefabs/Robot.prefab";

    [MenuItem("AR Robot/6 Add Effects (KP6)")]
    public static void AddEffects()
    {
        var confettiMat = ParticleMaterial("Confetti_Mat", Sprite(Fx + "/Textures/confetti_sheet.png"), false);
        var sparkMat = ParticleMaterial("Sparks_Mat", Sprite(Fx + "/Textures/spark.png"), true);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var model = root.transform.Find("Robot_Model") ?? root.transform;
        foreach (var n in new[] { "ConfettiEffect", "SparksEffect" })
        {
            var t = model.Find(n);
            if (t) Object.DestroyImmediate(t.gameObject);
        }
        Confetti(model, confettiMat);
        Sparks(model, sparkMat);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("AR Robot: у префаб Robot додано ConfettiEffect і SparksEffect.");
    }

    // ---------- 1. Конфеті, що падає зверху ----------
    static void Confetti(Transform parent, Material mat)
    {
        var go = new GameObject("ConfettiEffect");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 0.32f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = 6f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.016f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(Rainbow()) { mode = ParticleSystemGradientMode.RandomColor };
        main.maxParticles = 300;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission; em.rateOverTime = 25f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.4f, 0.01f, 0.4f);

        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.03f, -0.06f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);

        var rot = ps.rotationOverLifetime; rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);                     // конфеті крутиться

        var col = ps.colorOverLifetime; col.enabled = true;                  // Alpha 0 → 1 → 1 → 0
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(1, 0.9f), new GradientAlphaKey(0, 1) });
        col.color = g;

        var tsa = ps.textureSheetAnimation; tsa.enabled = true;              // 2×2: смужка, коло, трикутник, зірка
        tsa.numTilesX = 2; tsa.numTilesY = 2;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.999f);          // форма обирається навмання

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // ---------- 2. Іскри з «танцполу» під ногами ----------
    static void Sparks(Transform parent, Material mat)
    {
        var go = new GameObject("SparksEffect");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 0.005f, 0);
        go.transform.localRotation = Quaternion.Euler(-90, 0, 0);            // конус дивиться вгору
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.012f);
        var cg = new Gradient();
        cg.SetKeys(new[] { new GradientColorKey(new Color(0.3f, 0.95f, 1f), 0), new GradientColorKey(new Color(1f, 0.3f, 0.8f), 1) },
                   new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        main.startColor = new ParticleSystem.MinMaxGradient(cg) { mode = ParticleSystemGradientMode.RandomColor };
        main.maxParticles = 200;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f; sh.radius = 0.1f; sh.radiusThickness = 0f;            // іскри з краю кола

        var size = ps.sizeOverLifetime; size.enabled = true;                 // зменшуються до нуля
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));

        var noise = ps.noise; noise.enabled = true;
        noise.strength = 0.03f; noise.frequency = 1.5f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static Gradient Rainbow()
    {
        var g = new Gradient();
        g.SetKeys(new[] {
            new GradientColorKey(new Color(1f, 0.25f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
            new GradientColorKey(new Color(0.25f, 0.9f, 0.5f), 0.66f), new GradientColorKey(new Color(0.3f, 0.55f, 1f), 1f) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        return g;
    }

    static Texture2D Sprite(string path)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;          // Sprite (2D and UI)
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // URP: Particles/Unlit, Surface = Transparent, Blending = Alpha (конфеті) або Additive (іскри)
    static Material ParticleMaterial(string name, Texture2D tex, bool additive)
    {
        if (!AssetDatabase.IsValidFolder(Fx + "/Materials")) AssetDatabase.CreateFolder(Fx, "Materials");
        string path = $"{Fx}/Materials/{name}.mat";
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        var guiType = System.Type.GetType("UnityEditor.Rendering.Universal.ShaderGUI.ParticlesUnlitShader, Unity.RenderPipelines.Universal.Editor");
        if (guiType != null)
            guiType.GetMethod("ValidateMaterial", new[] { typeof(Material) })?.Invoke(System.Activator.CreateInstance(guiType), new object[] { m });
        else Debug.LogWarning("AR Robot: перевір Surface/Blending матеріалу " + name + " вручну.");
        EditorUtility.SetDirty(m);
        return m;
    }
}
