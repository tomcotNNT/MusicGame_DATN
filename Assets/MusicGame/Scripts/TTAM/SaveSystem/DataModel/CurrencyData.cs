using System;

[Serializable]
public class CurrencyData
{
    public int coin = 0;
    public int diamond = 0;
    public long totalCoinEarned;
    public long totalDiamondEarned;
    public long purchasedCoin;        // vàng nạp, không tính là đã kiếm
}