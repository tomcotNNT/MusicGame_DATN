
using System;
using System.Collections.Generic;

[Serializable]
public class PlayerData
{
    public int version = 1;
    public bool tutorialDone = false;

    public List<string> claimedAchievements = new List<string>();
    public ComboStatsData comboStats = new ComboStatsData();
    public List<int> unlockedCharacters = new List<int>();

    public CurrencyData currency = new CurrencyData();

    public List<LevelRecordData> levelRecords =
        new List<LevelRecordData>();

    public ProgressionData progression =
        new ProgressionData();

    public SettingsData settings =
        new SettingsData();

    public PlayTurnData playTurn =
        new PlayTurnData();

    public DailyMissionData dailyMission =
        new DailyMissionData();

    // Thưởng đăng nhập 7 ngày (save cũ không có trường này -> DailyLoginReward tự tạo)
    public LoginRewardData loginReward =
        new LoginRewardData();
}

[Serializable]
public class LoginRewardData
{
    public string lastClaimDay = "";   // "yyyy-MM-dd" (giờ máy), giống DailyMissions.Today
    public int streak;                 // Số ngày liên tiếp đã nhận (1..7, sang ngày 8 quay về 1)
}
