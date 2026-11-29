using System;

public static class GameClock
{
    private static long _currentUnixSeconds;

    public static long TotalSeconds => _currentUnixSeconds;

    public static DateTime Now => DateTimeOffset.FromUnixTimeSeconds(_currentUnixSeconds).ToLocalTime().DateTime;

    public static void Initialize(long savedUnixSeconds)
    {
        _currentUnixSeconds = savedUnixSeconds > 0
            ? savedUnixSeconds
            : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    public static void AdvanceSeconds(long deltaSeconds)
    {
        if (deltaSeconds <= 0) return;
        _currentUnixSeconds += deltaSeconds;
        if (SaveManager.CurrentSave != null)
        {
            SaveManager.CurrentSave.virtualClockSeconds = _currentUnixSeconds;
        }
    }

    /// <summary>
    /// 剧情模式下遇到时间锚点（如 "day2 | morning"）时推进虚拟时钟
    /// </summary>
    public static void AdvanceToSimulatedSlot(string gateExpression)
    {
        // 简单推演：根据时段把时间拨到次日对应整点，保证聊天气泡时间戳逼真
        DateTime current = Now;
        int targetHour = 21;
        if (gateExpression.Contains("morning")) targetHour = 9;
        else if (gateExpression.Contains("afternoon")) targetHour = 14;
        else if (gateExpression.Contains("night")) targetHour = 21;

        DateTime next = new DateTime(current.Year, current.Month, current.Day, targetHour, UnityEngine.Random.Range(5, 35), 0);
        if (next <= current)
            next = next.AddDays(1);

        long targetUnix = new DateTimeOffset(next).ToUnixTimeSeconds();
        AdvanceSeconds(targetUnix - _currentUnixSeconds);
    }
    // 获取当前真实 Unix 时间戳
    public static long GetCurrentRealUnixSeconds()
    {
        return DateTimeOffset.Now.ToUnixTimeSeconds();
    }
}