// КП5 — танцюючий робот Mixamo у шаблоні AR Mobile (AR Foundation).
// Меню "AR Robot": кроки 1–5 по черзі або "Do All Steps".
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RobotSetup
{
    public const string Root = "Assets/AR_Robot";
    const string ModelPath = Root + "/Models/Robot_Hip_Hop_Dance.fbx";
    const string Name = "Robot_Hip_Hop_Dance";

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // 1. Rig Humanoid, Scale Factor 0.2, Loop Time, персонаж на місці
    [MenuItem("AR Robot/1 Import Settings")]
    public static void ImportSettings()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        imp.globalScale = 0.1f;
        imp.animationType = ModelImporterAnimationType.Generic;   // скидаємо старий Avatar
        imp.SaveAndReimport();
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.SaveAndReimport();
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = "Hip_Hop_Dance";
            c.loopTime = true;
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        Debug.Log("AR Robot: Humanoid, Scale 0.1, Loop Time.");
    }

    // 2. Текстури з FBX + матеріали URP Lit
    [MenuItem("AR Robot/2 URP Materials")]
    public static void Materials()
    {
        string texDir = Root + "/Textures/Robot", matDir = Root + "/Materials";
        EnsureFolder(texDir); EnsureFolder(matDir);
        var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        imp.ExtractTextures(texDir);
        AssetDatabase.Refresh();
        var tex = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }).Select(AssetDatabase.GUIDToAssetPath).ToList();
        string normalPath = tex.FirstOrDefault(p => p.ToLower().Contains("normal"));
        if (normalPath != null)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport();
        }
        var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(tex.FirstOrDefault(p => p.ToLower().Contains("diffuse")));
        var normal = normalPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var src in AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>())
        {
            string mp = $"{matDir}/Robot_{src.name}.mat".Replace(':', '_');
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, mp); }
            m.shader = lit;
            if (diffuse) m.SetTexture("_BaseMap", diffuse);
            if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(m);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), m);
        }
        imp.SaveAndReimport();
        AssetDatabase.SaveAssets();
        Debug.Log("AR Robot: матеріали URP Lit створено.");
    }

    // 3. Animator Controller зі станом Hip_Hop_Dance
    [MenuItem("AR Robot/3 Animator Controller")]
    public static void Animator()
    {
        EnsureFolder(Root + "/Animators");
        var clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        string cp = Root + "/Animators/Robot_Dance.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp) ?? AnimatorController.CreateAnimatorControllerAtPath(cp);
        var sm = ctrl.layers[0].stateMachine;
        var st = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == "Hip_Hop_Dance") ?? sm.AddState("Hip_Hop_Dance");
        st.motion = clip;
        sm.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("AR Robot: Animator Controller Robot.controller.");
    }

    // 4. Префаб на основі CubeVariant, Object Spawner і кнопка в меню
    [MenuItem("AR Robot/4 Prefab + Spawner + Button")]
    public static void PrefabSpawnerButton()
    {
        EnsureFolder(Root + "/Prefabs");
        var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var spawner = all.FirstOrDefault(b => b.GetType().Name == "ObjectSpawner");
        var menu = all.FirstOrDefault(b => b.GetType().Name == "ARTemplateMenuManager");
        if (spawner == null || menu == null) { Debug.LogError("AR Robot: відкрий SampleScene."); return; }

        // префаб
        var cube = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("CubeVariant t:Prefab")[0]));
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(cube);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Robot";
        var oldR = inst.GetComponentInChildren<MeshRenderer>(true);
        var visual = oldR.gameObject;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        model.name = "Robot_Model";
        model.transform.SetParent(visual.transform.parent, false);
        model.transform.localScale = Vector3.one * 2f;   // робот у 2 рази більший за куб шаблону
        var anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Animators/Robot_Dance.controller");
        anim.applyRootMotion = false;
        var newR = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0).First();
        foreach (var comp in inst.GetComponentsInChildren<Component>(true))
        {
            if (comp == null || comp is Transform) continue;
            var so = new SerializedObject(comp); var it = so.GetIterator(); bool ch = false;
            while (it.Next(true))
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == oldR) { it.objectReferenceValue = newR; ch = true; }
            if (ch) so.ApplyModifiedPropertiesWithoutUndo();
        }
        var b = new Bounds(model.transform.position, Vector3.zero);
        foreach (var r in model.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        foreach (var c in visual.GetComponents<Collider>()) Object.DestroyImmediate(c);
        Object.DestroyImmediate(visual.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(visual.GetComponent<MeshFilter>());
        var box = visual.AddComponent<BoxCollider>();
        var ls = visual.transform.lossyScale;
        box.center = visual.transform.InverseTransformPoint(b.center);
        box.size = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
        var prefab = PrefabUtility.SaveAsPrefabAsset(inst, Root + "/Prefabs/Robot.prefab");
        Object.DestroyImmediate(inst);

        // Object Spawner
        var sso = new SerializedObject(spawner);
        var list = sso.FindProperty("m_ObjectPrefabs");
        int idx = -1;
        for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == prefab) idx = i;
        if (idx < 0) { idx = list.arraySize; list.arraySize++; list.GetArrayElementAtIndex(idx).objectReferenceValue = prefab; }
        sso.ApplyModifiedProperties();

        // кнопка в меню
        string iconPath = Root + "/Textures/robot_icon.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(iconPath);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.SaveAndReimport();
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(x => Enumerable.Range(0, x.onClick.GetPersistentEventCount()).Any(i => x.onClick.GetPersistentMethodName(i) == "SetObjectToSpawn"))
            .OrderBy(x => x.transform.GetSiblingIndex()).ToList();
        var btn = buttons.FirstOrDefault(x => x.name == "Button (Robot)");
        if (btn == null)
        {
            btn = Object.Instantiate(buttons.Last().gameObject, buttons.Last().transform.parent).GetComponent<Button>();
            btn.name = "Button (Robot)";
            btn.transform.SetAsLastSibling();
            buttons.Add(btn);
        }
        var img = btn.transform.Find("ObjectIcon")?.GetComponent<Image>();
        if (img) { img.sprite = icon; img.preserveAspect = true; }
        GameObject Sel(Button x) => x.transform.Find("SelectionBox")?.gameObject;
        while (btn.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(btn.onClick, 0);
        var setSpawn = (UnityEngine.Events.UnityAction<int>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<int>), menu, "SetObjectToSpawn");
        UnityEventTools.AddIntPersistentListener(btn.onClick, setSpawn, idx);
        foreach (var other in buttons) if (Sel(other)) UnityEventTools.AddBoolPersistentListener(btn.onClick, Sel(other).SetActive, other == btn);
        if (Sel(btn)) Sel(btn).SetActive(false);
        foreach (var other in buttons.Where(x => x != btn))
        {
            var sb = Sel(btn);
            if (sb && !Enumerable.Range(0, other.onClick.GetPersistentEventCount()).Any(i => other.onClick.GetPersistentTarget(i) == sb))
                UnityEventTools.AddBoolPersistentListener(other.onClick, sb.SetActive, false);
            EditorUtility.SetDirty(other);
        }
        EditorUtility.SetDirty(btn);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Debug.Log($"AR Robot: префаб Robot у Object Spawner [{idx}], кнопка Button (Robot).");
    }

    // 5. Музика
    [MenuItem("AR Robot/5 Music")]
    public static void Music()
    {
        var go = GameObject.Find("Music") ?? new GameObject("Music");
        var src = go.GetComponent<AudioSource>();
        if (src == null) src = go.AddComponent<AudioSource>();
        src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/robot_beat.wav");
        src.playOnAwake = true; src.loop = true; src.volume = 0.6f; src.spatialBlend = 0f;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("AR Robot: Music (robot_beat, Loop). Audio Listener: " + Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
    }

    [MenuItem("AR Robot/Do All Steps (KP5)")]
    public static void All()
    {
        ImportSettings(); Materials(); Animator(); PrefabSpawnerButton(); Music();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("AR Robot: КП5 — усі кроки виконано.");
    }

    // Скріншот вікна редактора у папку Screenshots поруч з Assets (Ctrl+Shift+K)
    [MenuItem("AR Robot/Screenshot %#k")]
    public static void Screenshot()
    {
        double t = EditorApplication.timeSinceStartup + 0.4;
        EditorApplication.CallbackFunction cb = null;
        cb = () =>
        {
            if (EditorApplication.timeSinceStartup < t) return;
            EditorApplication.update -= cb;
            var pos = EditorGUIUtility.GetMainWindowPosition();
            float k = EditorGUIUtility.pixelsPerPoint;
            int w = (int)(pos.width * k), h = (int)(pos.height * k);
            var px = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(new Vector2(pos.x * k, pos.y * k), w, h);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(px); tex.Apply();
            Directory.CreateDirectory("Screenshots");
            string f = $"Screenshots/shot_{System.DateTime.Now:HHmmss}.png";
            File.WriteAllBytes(f, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("Screenshot: " + Path.GetFullPath(f));
        };
        EditorApplication.update += cb;
    }
}
