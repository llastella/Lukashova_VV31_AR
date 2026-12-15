// Допоміжне для перевірки в Play Mode (XR Simulation): ставить обраний об'єкт
// на найбільшу знайдену горизонтальну площину так само, як дотик по екрану.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class RobotPreview
{
    [MenuItem("AR Robot/Preview: Spawn On Plane (Play Mode)")]
    public static void Spawn()
    {
        if (!Application.isPlaying) { Debug.LogWarning("AR Robot: увімкни Play Mode."); return; }
        var spawner = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(b => b.GetType().Name == "ObjectSpawner");
        var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(b => b.GetType().Name == "ARPlane").ToList();
        foreach (var p in all) Debug.Log($"AR Robot: plane {p.name} pos {p.transform.position} up {p.transform.up}");
        var cam = Camera.main.transform;
        var planes = all.Where(b => Vector3.Dot(b.transform.up, Vector3.up) > 0.9f && b.transform.position.y < cam.position.y - 0.5f).ToList();
        float floorY = planes.Count > 0 ? planes.OrderBy(p => p.transform.position.y).First().transform.position.y
                                        : cam.position.y - 1.5f;
        Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 pos = new Vector3(cam.position.x, floorY, cam.position.z) + fwd * 1.3f
                      + Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * 0.55f;
        var t = spawner.GetType();
        t.GetProperty("onlySpawnInView")?.SetValue(spawner, false);
        // те саме, що натискання кнопки Button (Robot) у меню
        var prefabs = (System.Collections.Generic.List<GameObject>)t.GetProperty("objectPrefabs").GetValue(spawner);
        t.GetProperty("spawnOptionIndex").SetValue(spawner, prefabs.FindIndex(g => g != null && g.name == "Robot"));
        var ok = t.GetMethod("TrySpawnObject").Invoke(spawner, new object[] { pos, Vector3.up });
        Debug.Log($"AR Robot: spawn at {pos} -> {ok}");
        var coaching = GameObject.Find("Coaching UI");
        if (coaching != null) coaching.SetActive(false);
    }
}
