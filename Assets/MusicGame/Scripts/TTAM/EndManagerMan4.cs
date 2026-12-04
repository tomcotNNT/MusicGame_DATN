using UnityEngine;

/// <summary>Bảng kết thúc màn 4 (boss đứng yên). Sao 3 = hạ được boss. Logic chung ở EndGameBase.</summary>
public class EndGameManMan4 : EndGameBase
{
    [Header("Spawner màn 4")]
    [SerializeField] private Boss4RhythmSpawner spawner;

    private bool bossDefeated;

    protected override string DefaultBossName => "GIGADEON";

    // Câu kết khi thắng: Màn 4 – trận cuối: phá điểm neo cuối, trận pháp sụp đổ
    protected override string DefaultWinStory =>
        "THE LAST ANCHOR FALLS! THE GRAVES' FORMATION COLLAPSES - ASTERISK IS SAFE!";

    protected override void Awake()
    {
        base.Awake();
        if (spawner == null) spawner = FindFirstObjectByType<Boss4RhythmSpawner>();
    }

    protected override void SubscribeSongEnded(bool subscribe)
    {
        if (subscribe)
        {
            bossDefeated = false;
            Boss4Controller.AnyBossDefeated += OnBossDefeated;
            if (spawner != null) spawner.SongEnded += OnSongEnded;
        }
        else
        {
            Boss4Controller.AnyBossDefeated -= OnBossDefeated;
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
            Boss4Controller b = spawner != null ? spawner.Boss : null;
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
