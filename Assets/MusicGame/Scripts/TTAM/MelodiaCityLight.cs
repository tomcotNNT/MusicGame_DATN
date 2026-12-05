using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Cốt truyện Màn 1: Melodia tối om khi mất âm thanh, sáng dần theo âm thanh được trả lại + máu boss mất,
/// rực lên khi hạ Vargo. Nhuộm màu các lớp nền (ParallaxLayer) và mặt đường; không đụng nhân vật, đồ rơi, vòng bấm.
/// Tự tạo khi vào scene Man1 – không sửa scene. Tắt: đặt Enabled = false.
/// </summary>
public class MelodiaCityLight : MonoBehaviour
{
    private const bool Enabled = true;
    private const string SceneName = "Man1";
    private const float SoundShare = 0.7f;         // 70% độ sáng theo âm thanh (18 nốt đầu), 30% theo máu boss
    private const float Smooth = 0.5f;             // giây
    private const float FlashTime = 1.2f;          // hạ boss: rực lên rồi về màu gốc

    private static readonly Color DarkCity = new Color(0.30f, 0.30f, 0.46f);
    private static readonly Color DarkRoad = new Color(0.62f, 0.62f, 0.74f);   // đường tối ít hơn để vẫn nhìn rõ

    private struct Tinted
    {
        public SpriteRenderer renderer;
        public Color color, dark;
    }

    private readonly List<Tinted> items = new List<Tinted>();
    private Boss1RhythmSpawner spawner;
    private float light01;
    private float flash = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Enabled || scene.name != SceneName || FindFirstObjectByType<MelodiaCityLight>() != null) return;

        var go = new GameObject("MelodiaCityLight (auto)");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<MelodiaCityLight>();
    }

    // Start chạy sau Awake của ParallaxLayer -> lấy đủ cả ảnh nền được nhân bản
    private void Start()
    {
        spawner = FindFirstObjectByType<Boss1RhythmSpawner>();
        if (spawner == null) { enabled = false; return; }

        foreach (ParallaxLayer layer in FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None))
            Collect(layer.transform, DarkCity);

        GameObject road = GameObject.Find("Map/Lane");
        if (road != null) Collect(road.transform, DarkRoad);

        Apply();
    }

    private void Collect(Transform root, Color dark)
    {
        foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (items.Exists(i => i.renderer == r)) continue;
            items.Add(new Tinted { renderer = r, color = r.color, dark = dark });
        }
    }

    private void LateUpdate()
    {
        float target = 1f;
        if (!spawner.BossDefeated)
        {
            Boss1Controller b = spawner.Boss;
            float damage = b != null && b.MaxHp > 0 && spawner.IsPlaying ? 1f - (float)b.CurrentHp / b.MaxHp : 0f;
            target = SoundShare * spawner.SoundRestored + (1f - SoundShare) * damage;
        }
        else if (flash < 0f) flash = 0f;

        light01 = Mathf.Lerp(light01, target, 1f - Mathf.Exp(-Time.deltaTime / Smooth));
        if (flash >= 0f && flash < FlashTime) flash += Time.deltaTime;

        Apply();
    }

    private void Apply()
    {
        float boost = flash >= 0f ? 1f + 0.35f * Mathf.Clamp01(1f - flash / FlashTime) : 1f;
        foreach (Tinted i in items)
        {
            if (i.renderer == null) continue;
            Color c = i.color * Color.Lerp(i.dark, Color.white, light01) * boost;
            c.a = i.color.a;
            i.renderer.color = c;
        }
    }
}
