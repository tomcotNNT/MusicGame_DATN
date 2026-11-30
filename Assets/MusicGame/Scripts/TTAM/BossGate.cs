using System;
using UnityEngine;

/// <summary>
/// Luật "Cổng Boss X%" dùng chung cho 4 màn.
///   - Máu boss = tổng số nốt của bài x bossHpRatio (spawner tự tính khi bắt đầu bài,
///     nên đổi sang bài nhạc / file MIDI khác thì máu boss tự tính lại theo số nốt mới).
///   - Mỗi nốt đánh trúng trừ 1 máu.
///   - Đủ X% trước khi hết bài: boss bị hạ -> ngừng sinh nốt, xoá nốt đang bay (không tính Miss),
///     boss chạy hiệu ứng kết liễu riêng của màn, hiện "BOSS DEFEATED!" + nút SKIP,
///     nhạc chạy tiếp tới hết bài rồi hiện bảng tổng kết.
///   - Hết bài mà chưa đủ X%: boss còn sống -> bảng tổng kết, không có sao Boss.
/// Spawner của mỗi màn cài interface này để nút SKIP gọi được.
/// </summary>
public interface IBossGateSpawner
{
    /// <summary>Boss đã bị hạ trong bài này chưa.</summary>
    bool BossDefeated { get; }

    /// <summary>Kết thúc bài ngay (nút SKIP sau khi hạ boss): dừng nhạc, báo SongEnded -> bảng tổng kết.</summary>
    void SkipToEnd();
}

public static class BossGate
{
    /// <summary>Báo cho các hệ thống khác (HUD, âm thanh...) khi boss vừa bị hạ.</summary>
    public static event Action Defeated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Defeated = null;

    /// <summary>Spawner gọi đúng 1 lần, ngay khi boss hết máu.</summary>
    public static void RaiseDefeated(IBossGateSpawner spawner)
    {
        BossDefeatOverlay.Show(spawner);
        Defeated?.Invoke();
    }
}
