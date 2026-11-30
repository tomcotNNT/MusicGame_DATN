using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Dựng bộ animation cho boss Màn 1 từ sprite sheet "Xbox 360.png" bằng 1 lần bấm menu:
///   Tools > BeatRun > Boss Màn 1 > Dựng animation
/// Việc tool làm (chạy lại nhiều lần vẫn an toàn, kết quả giống nhau):
///   1. Chỉnh pivot các khung mới để chân luôn chạm đất (khung nằm / ngã không bị lơ lửng).
///      Không đụng các khung của Idle / Attack1 / Attack2 đang dùng.
///   2. Tạo / cập nhật các clip Boss1_*.anim trong thư mục Animation của boss.
///   3. Thêm tham số + trạng thái + chuyển trạng thái vào "Xbox 360_0.controller".
///   4. Gán khung hồn ma + thời gian cho Boss1Controller trong scene đang mở (nhớ Save scene).
/// </summary>
public static class Boss1AnimationBuilder
{
    private const string SheetPath = "Assets/MusicGame/Member/Viet/Boss/Xbox 360.png";
    private const string AnimDir = "Assets/MusicGame/Member/Viet/Boss/Animation";
    private const string ControllerPath = AnimDir + "/Xbox 360_0.controller";
    private const string Prefix = "Xbox 360_";

    // Khung đứng chuẩn (khung đầu của Idle): dùng chiều cao của nó làm mốc mặt đất
    private const int ReferenceFrame = 0;

    // Khung của các clip có sẵn -> giữ nguyên pivot
    private static readonly int[] ProtectedFrames = Concat(Range(0, 7), Range(410, 419), Range(561, 569));

    private class ClipDef
    {
        public string state;      // tên trạng thái trong Animator
        public string file;       // tên file .anim
        public int[] frames;
        public float fps;
        public bool loop;
        public string trigger;    // null = không vào bằng trigger (Idle nổi giận dùng bool)
    }

    // Die: ngã (224, 225) -> rơi + nằm (231-238) -> nằm yên -> tan thành khói tím (262 ... 255)
    private static readonly int[] DieFrames =
        Concat(Frames(224, 225), Range(231, 238), Repeat(238, 4), Frames(262, 263, 264, 266, 254, 255));

    // Thời điểm xác bắt đầu tan (khung 262) -> lúc hồn tách ra
    private const int DieDissolveIndex = 2 + 8 + 4;
    private const float DieFps = 12f;

    private static readonly ClipDef[] Clips =
    {
        new ClipDef { state = "Hit",          file = "Boss1_Hit",          frames = Frames(200, 201, 202, 203), fps = 14, loop = false, trigger = "Hit" },
        new ClipDef { state = "AttackHeavy",  file = "Boss1_AttackHeavy",  frames = Range(402, 409),            fps = 14, loop = false, trigger = "AttackHeavy" },
        new ClipDef { state = "Taunt",        file = "Boss1_Taunt",        frames = Range(302, 309),            fps = 10, loop = false, trigger = "Taunt" },
        new ClipDef { state = "Stagger",      file = "Boss1_Stagger",      frames = Range(216, 220),            fps = 10, loop = false, trigger = "Stagger" },
        new ClipDef { state = "IdleEnraged",  file = "Boss1_IdleEnraged",  frames = Range(246, 249),            fps = 8,  loop = true,  trigger = null },
        new ClipDef { state = "Die",          file = "Boss1_Die",          frames = DieFrames,                  fps = DieFps, loop = false, trigger = "Die" },
    };

    private const string EnragedParam = "Enraged";

    // Hồn ma tím: lơ lửng lặp + dang tay tung chiêu
    private static readonly int[] SoulIdle = Range(668, 673);
    private static readonly int[] SoulCast = Frames(682, 678, 682);

    [MenuItem("Tools/BeatRun/Boss Màn 1/Dựng animation (Hit, Đòn mạnh, Taunt, Choáng, Nổi giận, Die, Hồn)")]
    private static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath) == null)
        {
            EditorUtility.DisplayDialog("Boss Màn 1", "Không tìm thấy sprite sheet:\n" + SheetPath, "OK");
            return;
        }

        var report = new List<string>();

        // 1. Pivot chạm đất cho các khung mới
        var newFrames = new HashSet<int>(Clips.SelectMany(c => c.frames));
        newFrames.ExceptWith(ProtectedFrames);
        int pivots = GroundPivots(newFrames);
        report.Add("Chỉnh pivot chạm đất: " + pivots + " khung");

        Dictionary<string, Sprite> sprites = LoadSprites();

        // 2. Clip
        var clips = new Dictionary<string, AnimationClip>();
        foreach (ClipDef def in Clips)
        {
            AnimationClip clip = MakeClip(def, sprites);
            if (clip != null) clips[def.state] = clip;
        }
        report.Add("Tạo / cập nhật clip: " + clips.Count + "/" + Clips.Length);

        // 3. Animator
        string ctrlMsg = SetupController(clips);
        report.Add(ctrlMsg);

        AssetDatabase.SaveAssets();

        // 4. Scene
        report.Add(SetupSceneBosses(sprites));

        string msg = string.Join("\n", report);
        Debug.Log("[Boss1AnimationBuilder]\n" + msg);
        EditorUtility.DisplayDialog("Boss Màn 1 - Dựng animation", msg, "OK");
    }

    // ===============================================================
    // 1. PIVOT
    // ===============================================================
    private static int GroundPivots(HashSet<int> frames)
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null) return 0;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        SpriteRect[] rects = dp.GetSpriteRects();
        SpriteRect reference = rects.FirstOrDefault(r => r.name == Prefix + ReferenceFrame);
        if (reference == null) return 0;

        // Tâm khung đứng chuẩn cách chân bao nhiêu pixel -> mọi khung mới giữ đúng khoảng cách đó
        float groundToPivot = reference.rect.height * GetPivot(reference).y;
        int changed = 0;

        foreach (SpriteRect r in rects)
        {
            if (!TryIndex(r.name, out int idx) || !frames.Contains(idx) || r.rect.height <= 0f)
                continue;

            var pivot = new Vector2(0.5f, groundToPivot / r.rect.height);
            if (r.alignment == SpriteAlignment.Custom && (r.pivot - pivot).sqrMagnitude < 1e-6f)
                continue;

            r.alignment = SpriteAlignment.Custom;
            r.pivot = pivot;
            changed++;
        }

        if (changed > 0)
        {
            dp.SetSpriteRects(rects);
            dp.Apply();
            importer.SaveAndReimport();
        }

        return changed;
    }

    private static Vector2 GetPivot(SpriteRect r)
    {
        switch (r.alignment)
        {
            case SpriteAlignment.Custom: return r.pivot;
            case SpriteAlignment.BottomCenter: return new Vector2(0.5f, 0f);
            case SpriteAlignment.TopCenter: return new Vector2(0.5f, 1f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }

    // ===============================================================
    // 2. CLIP
    // ===============================================================
    private static AnimationClip MakeClip(ClipDef def, Dictionary<string, Sprite> sprites)
    {
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < def.frames.Length; i++)
        {
            if (!sprites.TryGetValue(Prefix + def.frames[i], out Sprite s))
            {
                Debug.LogError("[Boss1AnimationBuilder] Thiếu sprite " + Prefix + def.frames[i] + " cho clip " + def.file);
                return null;
            }
            keys.Add(new ObjectReferenceKeyframe { time = i / def.fps, value = s });
        }

        // Thêm 1 key cuối để khung cuối cũng được hiện đủ 1 nhịp
        keys.Add(new ObjectReferenceKeyframe { time = def.frames.Length / def.fps, value = keys[keys.Count - 1].value });

        string path = AnimDir + "/" + def.file + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip();

        clip.frameRate = def.fps;
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = def.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);

        return clip;
    }

    // ===============================================================
    // 3. ANIMATOR
    // ===============================================================
    private static string SetupController(Dictionary<string, AnimationClip> clips)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ctrl == null) return "KHÔNG tìm thấy Animator Controller: " + ControllerPath;

        foreach (ClipDef def in Clips)
            if (def.trigger != null) EnsureParam(ctrl, def.trigger, AnimatorControllerParameterType.Trigger);
        EnsureParam(ctrl, EnragedParam, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle") ?? sm.defaultState;
        if (idle == null) return "Animator không có trạng thái Idle - bỏ qua bước nối trạng thái.";

        var ours = new Dictionary<string, AnimatorState>();
        int row = 0;
        foreach (ClipDef def in Clips)
        {
            if (!clips.TryGetValue(def.state, out AnimationClip clip)) continue;

            AnimatorState st = FindState(sm, def.state) ??
                               sm.AddState(def.state, new Vector3(650f, -60f + row * 70f, 0f));
            st.motion = clip;
            st.writeDefaultValues = false;
            ours[def.state] = st;
            row++;
        }

        // Xoá các chuyển trạng thái cũ do tool tạo (để chạy lại không bị nhân đôi)
        foreach (AnimatorStateTransition t in sm.anyStateTransitions.ToArray())
            if (t.destinationState != null && ours.ContainsValue(t.destinationState))
                sm.RemoveAnyStateTransition(t);
        foreach (AnimatorState st in ours.Values)
            foreach (AnimatorStateTransition t in st.transitions.ToArray())
                st.RemoveTransition(t);
        foreach (AnimatorStateTransition t in idle.transitions.ToArray())
            if (t.destinationState != null && ours.ContainsValue(t.destinationState))
                idle.RemoveTransition(t);

        foreach (ClipDef def in Clips)
        {
            if (!ours.TryGetValue(def.state, out AnimatorState st)) continue;

            // Vào bằng trigger từ bất kỳ trạng thái nào
            if (def.trigger != null)
            {
                AnimatorStateTransition enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0f, def.trigger);
                enter.hasExitTime = false;
                enter.hasFixedDuration = true;
                enter.duration = 0f;
                enter.canTransitionToSelf = def.state == "Hit";   // trúng liên tục -> giật lại từ đầu
            }

            // Đòn / biểu cảm chạy xong -> về Idle (Die thì nằm yên ở khung cuối)
            if (!def.loop && def.state != "Die")
            {
                AnimatorStateTransition back = st.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 1f;
                back.hasFixedDuration = true;
                back.duration = 0f;
            }
        }

        // Nổi giận: Idle <-> IdleEnraged theo bool
        if (ours.TryGetValue("IdleEnraged", out AnimatorState enraged))
        {
            AnimatorStateTransition toRage = idle.AddTransition(enraged);
            toRage.AddCondition(AnimatorConditionMode.If, 0f, EnragedParam);
            toRage.hasExitTime = false;
            toRage.duration = 0f;

            AnimatorStateTransition toCalm = enraged.AddTransition(idle);
            toCalm.AddCondition(AnimatorConditionMode.IfNot, 0f, EnragedParam);
            toCalm.hasExitTime = false;
            toCalm.duration = 0f;
        }

        EditorUtility.SetDirty(ctrl);
        return "Animator: " + ours.Count + " trạng thái mới, tham số " +
               string.Join(", ", Clips.Where(c => c.trigger != null).Select(c => c.trigger)) + ", " + EnragedParam;
    }

    private static void EnsureParam(AnimatorController ctrl, string name, AnimatorControllerParameterType type)
    {
        AnimatorControllerParameter existing = ctrl.parameters.FirstOrDefault(p => p.name == name);
        if (existing == null)
        {
            ctrl.AddParameter(name, type);
            return;
        }

        if (existing.type != type)
            Debug.LogWarning($"[Boss1AnimationBuilder] Tham số '{name}' đang là {existing.type}, cần {type}. Hãy sửa tay trong Animator.");
    }

    private static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState c in sm.states)
            if (c.state.name == name) return c.state;
        return null;
    }

    // ===============================================================
    // 4. SCENE
    // ===============================================================
    private static string SetupSceneBosses(Dictionary<string, Sprite> sprites)
    {
        Boss1Controller[] bosses = Object.FindObjectsByType<Boss1Controller>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (bosses.Length == 0)
            return "Chưa gán khung hồn: hãy MỞ scene Man1 rồi bấm lại menu này.";

        Sprite[] idle = SoulIdle.Select(i => sprites.TryGetValue(Prefix + i, out Sprite s) ? s : null).Where(s => s != null).ToArray();
        Sprite[] cast = SoulCast.Select(i => sprites.TryGetValue(Prefix + i, out Sprite s) ? s : null).Where(s => s != null).ToArray();

        foreach (Boss1Controller boss in bosses)
        {
            var so = new SerializedObject(boss);
            SetSprites(so.FindProperty("soulIdleFrames"), idle);
            SetSprites(so.FindProperty("soulCastFrames"), cast);
            so.FindProperty("soulFps").floatValue = 10f;
            so.FindProperty("soulTint").colorValue = Color.white;   // sprite ma đã có màu tím sẵn
            so.FindProperty("soulAlpha").floatValue = 0.85f;
            so.FindProperty("soulRise").floatValue = 1.2f;
            so.FindProperty("soulDelay").floatValue = DieDissolveIndex / DieFps;
            so.FindProperty("corpseFadeTo").floatValue = 0f;
            so.FindProperty("corpseFadeDelay").floatValue = 0.25f;
            so.FindProperty("corpseFadeTime").floatValue = 0.4f;
            so.FindProperty("hitTrigger").stringValue = "Hit";
            so.FindProperty("dieTrigger").stringValue = "Die";
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(boss.gameObject.scene);
        }

        return "Gán khung hồn ma cho " + bosses.Length + " boss trong scene -> nhớ Ctrl+S để lưu scene.";
    }

    private static void SetSprites(SerializedProperty arr, Sprite[] sprites)
    {
        if (arr == null) return;
        arr.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    // ===============================================================
    // TIỆN ÍCH
    // ===============================================================
    private static Dictionary<string, Sprite> LoadSprites()
    {
        var dict = new Dictionary<string, Sprite>();
        foreach (Sprite s in AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>())
            dict[s.name] = s;
        return dict;
    }

    private static bool TryIndex(string spriteName, out int index)
    {
        index = -1;
        return spriteName != null && spriteName.StartsWith(Prefix) &&
               int.TryParse(spriteName.Substring(Prefix.Length), out index);
    }

    private static int[] Range(int from, int to) => Enumerable.Range(from, to - from + 1).ToArray();
    private static int[] Frames(params int[] f) => f;
    private static int[] Repeat(int frame, int count) => Enumerable.Repeat(frame, count).ToArray();
    private static int[] Concat(params int[][] parts) => parts.SelectMany(p => p).ToArray();
}
