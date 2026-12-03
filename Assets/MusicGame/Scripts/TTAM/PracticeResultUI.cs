using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng kết quả Phòng luyện tập / Hướng dẫn (dựng bằng NeonUI, cùng phong cách bảng kết quả và menu Pause).
/// Không sao, không vàng: chỉ độ chính xác, Perfect / Great / Miss, combo cao nhất, kỷ lục luyện tập theo bài.
/// </summary>
public class PracticeResultUI : MonoBehaviour
{
    private const int CanvasOrder = 490;   // cùng chỗ bảng kết quả thường

    public static void Show(ScoreSystem score, ComboSystem combo)
    {
        var go = new GameObject("PracticeResult (auto)");
        go.AddComponent<PracticeResultUI>().Build(score, combo);
    }

    private RectTransform card;
    private float t;

    private void Build(ScoreSystem score, ComboSystem combo)
    {
        bool tutorial = PracticeMode.IsTutorial;
        if (tutorial) PracticeMode.CompleteTutorial();

        int perfect = score != null ? score.PerfectCount : 0;
        int great = score != null ? score.GreatCount : 0;
        int good = score != null ? score.GoodCount : 0;
        int miss = score != null ? score.MissCount : 0;
        int total = perfect + great + good + miss;
        // Perfect 100%, Great 70%, Good 40%
        int accuracy = total > 0 ? Mathf.RoundToInt(100f * (perfect + 0.7f * great + 0.4f * good) / total) : 0;
        int maxCombo = combo != null ? combo.MaxCombo : 0;

        string song = LevelManager.CurrentSongName;
        // Kỷ lục riêng theo độ khó (Normal giữ khoá cũ)
        bool custom = PracticeSettings.Active && PracticeSettings.Difficulty != PracticeDifficulty.Normal;
        string recordKey = custom ? song + "_" + PracticeSettings.Difficulty : song;
        int oldBest = PracticeMode.BestAccuracy(recordKey);
        bool newBest = !tutorial && PracticeMode.SaveBest(recordKey, accuracy);
        if (PracticeSettings.Active) song += " - " + PracticeSettings.Difficulty;

        TMP_FontAsset font = NeonUI.FindGameFont();
        NeonUI.MakeCanvas(gameObject, CanvasOrder);
        Transform root = transform;

        var dim = NeonUI.Img("Dim", root, null, NeonUI.Dim, Vector2.zero, false);
        NeonUI.Stretch(dim.rectTransform);

        NeonUI.Img("Shadow", root, NeonUI.FrameSprite(), new Color(0, 0, 0, 0.55f), new Vector2(920, 640))
            .rectTransform.anchoredPosition = new Vector2(14, -16);
        card = NeonUI.Img("Card", root, NeonUI.FrameSprite(), Color.white, new Vector2(920, 640)).rectTransform;

        NeonUI.Text("Title", card, tutorial ? "TUTORIAL COMPLETE!" : "PRACTICE", tutorial ? 72 : 92,
                    NeonUI.Yellow, new Vector2(0, 238), new Vector2(860, 120), font, 0.25f);
        NeonUI.Text("Song", card, tutorial ? "YOU ARE READY FOR THE GUILD MISSIONS!" : song.ToUpperInvariant(), 34, NeonUI.Cyan,
                    new Vector2(0, 166), new Vector2(860, 50), font);

        NeonUI.Text("AccLabel", card, "ACCURACY", 36, Color.white, new Vector2(0, 104), new Vector2(600, 50), font);
        NeonUI.Text("Acc", card, accuracy + "%", 110, accuracy >= 90 ? NeonUI.Yellow : accuracy >= 70 ? NeonUI.Mint : NeonUI.Pink,
                    new Vector2(0, 32), new Vector2(600, 120), font, 0.25f);

        string best = tutorial ? "" : newBest ? "NEW RECORD!" : "BEST: " + Mathf.Max(oldBest, accuracy) + "%";
        NeonUI.Text("Best", card, best, 34, newBest ? NeonUI.Yellow : new Color(1f, 1f, 1f, 0.75f),
                    new Vector2(0, -36), new Vector2(600, 50), font);

        Stat(card, "PERFECT", perfect, NeonUI.Yellow, -300, font);
        Stat(card, "GREAT", great, NeonUI.Mint, -100, font);
        Stat(card, "MISS", miss, NeonUI.Red, 100, font);
        Stat(card, "MAX COMBO", maxCombo, NeonUI.Cyan, 300, font);

        if (tutorial)
        {
            NeonUI.MakeButton(card, "LOBBY", NeonUI.Pink, new Vector2(-190, -238), new Vector2(340, 104), 46,
                              PracticeMode.BackToLobby, font);
            NeonUI.MakeButton(card, "PRACTICE", NeonUI.Violet, new Vector2(190, -238), new Vector2(340, 104), 46,
                              PracticeMode.OpenPractice, font);
        }
        else
        {
            NeonUI.MakeButton(card, "REPLAY", NeonUI.Pink, new Vector2(-190, -238), new Vector2(340, 104), 50,
                              PracticeMode.Replay, font);
            NeonUI.MakeButton(card, "LOBBY", NeonUI.Violet, new Vector2(190, -238), new Vector2(340, 104), 50,
                              PracticeMode.BackToLobby, font);
        }

        card.localScale = Vector3.one * 0.6f;
    }

    private static void Stat(RectTransform parent, string label, int value, Color c, float x, TMP_FontAsset font)
    {
        NeonUI.Text(label, parent, label, 26, c, new Vector2(x, -96), new Vector2(200, 40), font);
        NeonUI.Text(label + "Value", parent, value.ToString(), 52, Color.white, new Vector2(x, -146), new Vector2(200, 64), font);
    }

    private void Update()
    {
        // Bật ra
        if (card == null || t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.35f);
        card.localScale = Vector3.one * NeonUI.BackOut(0.6f, 1f, t);
    }
}
