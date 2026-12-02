using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Công cụ cho Phòng luyện tập / Hướng dẫn.</summary>
public static class PracticeMenu
{
    private const string LobbyScenePath = "Assets/Scenes/TTAM/SelectSong.unity";
    private const string FramePath = "Assets/MusicGame/Prefabs/Member/Long/UIPack/New/Khung giao diện pixel neon xanh tím.png";
    private const string FontPath = "Assets/MusicGame/Font/HollyBerryPop-LVxvE SDF.asset";

    [MenuItem("Tools/BeatRun/Reset hướng dẫn lần đầu")]
    private static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey("TutorialDone");
        PlayerPrefs.Save();
        Debug.Log("[BeatRun] Đã xoá cờ TutorialDone – vào sảnh sẽ tự mở hướng dẫn.");
    }

    /// <summary>
    /// Tạo nút PRACTICE thành object thật trong scene sảnh (SelectSong) để chỉnh tay:
    /// ảnh khung neon (UIPack/New) + chữ HollyBerryPop + Button (OnClick -> PracticeButton.Open).
    /// Đặt ở hàng dưới, giữa SETTING và PLAY. Chạy xong nhớ Ctrl+S lưu scene.
    /// </summary>
    [MenuItem("Tools/BeatRun/Tạo nút PRACTICE trong sảnh")]
    private static void CreateLobbyButton()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != LobbyScenePath)
        {
            if (!EditorUtility.DisplayDialog("Tạo nút PRACTICE", "Cần mở scene SelectSong. Mở ngay?", "Mở", "Huỷ")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(LobbyScenePath);
        }

        PracticeButton existing = Object.FindFirstObjectByType<PracticeButton>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            EditorGUIUtility.PingObject(existing.gameObject);
            Debug.Log("[BeatRun] Sảnh đã có nút PRACTICE – đã chọn sẵn để chỉnh.");
            return;
        }

        // Canvas chính của sảnh (có nhóm "Buttons")
        Transform canvas = null, buttons = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Canvas>() == null) continue;
            Transform b = root.transform.Find("Buttons");
            if (b != null) { canvas = root.transform; buttons = b; break; }
            if (canvas == null && root.name == "Canvas") canvas = root.transform;
        }
        if (canvas == null) { Debug.LogError("[BeatRun] Không tìm thấy Canvas trong SelectSong."); return; }

        // Nút: ảnh khung neon
        var go = new GameObject("PracticeButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        Undo.RegisterCreatedObjectUndo(go, "Tạo nút PRACTICE");
        go.layer = canvas.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        if (buttons != null) rt.SetSiblingIndex(buttons.GetSiblingIndex() + 1);   // popup đứng sau vẫn đè lên
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-370f, 120f);
        rt.sizeDelta = new Vector2(300f, 110f);

        var img = go.GetComponent<Image>();
        Sprite frame = AssetDatabase.LoadAllAssetsAtPath(FramePath).OfType<Sprite>()
                                    .OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
        if (frame != null) img.sprite = frame;
        else Debug.LogWarning("[BeatRun] Không tải được ảnh khung " + FramePath + " – kéo ảnh khác vào ô Source Image.");
        img.preserveAspect = false;

        var btn = go.GetComponent<Button>();
        var pb = go.AddComponent<PracticeButton>();
        UnityEventTools.AddPersistentListener(btn.onClick, pb.Open);   // hiện trong ô OnClick, sửa được

        // Chữ PRACTICE – font chính của game
        var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.layer = go.layer;
        var trt = (RectTransform)textGo.transform;
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(20f, 10f);
        trt.offsetMax = new Vector2(-20f, -10f);

        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null) tmp.font = font;
        tmp.text = "PRACTICE";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 20f;
        tmp.fontSizeMax = 46f;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject(go);
        Debug.Log("[BeatRun] Đã tạo nút PRACTICE trong sảnh (Canvas). Chỉnh vị trí/ảnh/chữ tuỳ ý rồi Ctrl+S lưu scene.");
    }
}
