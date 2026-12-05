using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Bảng kết thúc màn 2 (boss). Sao 3 = hạ được boss. Logic chung ở EndGameBase.</summary>
public class EndGameManager : EndGameBase
{
    [Header("Spawner màn 2")]
    [FormerlySerializedAs("pianoKeySpawner")]
    [SerializeField] private BossSpawner2 spawner;

    private bool bossDefeated;

    // Cốt truyện Màn 2: pháp sư trùm mũ lộ mặt – Count Noctis, chúa tể ma cà rồng
    protected override string DefaultBossName => "NOCTIS";
    protected override string ScoreStarName => "CLEANSE BEASTS";
    protected override string ComboStarName => "BREAK RITUAL";
    protected override string BossStarName => "DEFEAT NOCTIS";

    // Câu kết khi thắng: Màn 2 – nghi thức bị phá, dấu ấn bia mộ thứ hai
    protected override string DefaultWinStory =>
        "THE RITUAL IS BROKEN! THE SAME GRAVE MARK GLOWS ON THE ALTAR...";

    protected override void Awake()
    {
        base.Awake();
        if (spawner == null) spawner = FindFirstObjectByType<BossSpawner2>();
    }

    protected override void SubscribeSongEnded(bool subscribe)
    {
        if (subscribe)
        {
            bossDefeated = false;
            BossController2.AnyBossDefeated += OnBossDefeated;
            if (spawner != null) spawner.SongEnded += OnSongEnded;
        }
        else
        {
            BossController2.AnyBossDefeated -= OnBossDefeated;
            if (spawner != null) spawner.SongEnded -= OnSongEnded;
        }
    }

    private void OnBossDefeated() => bossDefeated = true;

    // Thanh sao lúc chơi
    protected override int LiveTotalNotes => spawner != null ? spawner.TotalNotes : 0;

    protected override float LiveThirdStarProgress
    {
        get
        {
            BossController2 b = spawner != null ? spawner.Boss : null;
            if (b == null) return bossDefeated ? 1f : -1f;
            return BossProgress(b.CurrentHp, b.MaxHp, bossDefeated || b.IsDefeated);
        }
    }

    protected override bool EvaluateThirdStar(out object arg0, out object arg1)
    {
        arg0 = "";
        arg1 = "";
        return bossDefeated;
    }
}
