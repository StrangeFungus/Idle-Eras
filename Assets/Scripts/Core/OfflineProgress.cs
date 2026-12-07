using System;
using System.Globalization;

namespace IdleEras.Core
{
    public struct OfflineWindow
    {
        public double elapsedSeconds;
        public double fullRateSeconds;
        public double reducedRateSeconds;
        public double effectiveSeconds;
        public double reducedRate;
    }

    /// <summary>
    /// Full action rate for the first 24 hours offline, then a reduced rate with no cutoff.
    /// The reduced fraction is a filled gap: the design requires a reduction and does not give the percentage.
    /// </summary>
    public static class OfflineProgress
    {
        public const double FullRateSeconds = 24d * 60d * 60d;
        public const double DefaultReducedRate = 0.25d;

        public static OfflineWindow Calculate(DateTime lastUtc, DateTime nowUtc, double reducedRate)
        {
            if (reducedRate < 0d)
                reducedRate = 0d;
            if (reducedRate > 1d)
                reducedRate = 1d;

            if (nowUtc < lastUtc)
                nowUtc = lastUtc;

            double elapsed = (nowUtc - lastUtc).TotalSeconds;
            double full = Math.Min(elapsed, FullRateSeconds);
            double reducedSpan = Math.Max(0d, elapsed - FullRateSeconds);
            return new OfflineWindow
            {
                elapsedSeconds = elapsed,
                fullRateSeconds = full,
                reducedRateSeconds = reducedSpan,
                effectiveSeconds = full + reducedSpan * reducedRate,
                reducedRate = reducedRate
            };
        }

        public static OfflineWindow ApplyTo(PlayerData data, DateTime nowUtc, double reducedRate)
        {
            if (data == null)
                return default;

            nowUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
            if (string.IsNullOrEmpty(data.offlineTimestampUtc)
                || !DateTime.TryParse(data.offlineTimestampUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime last))
            {
                data.offlineTimestampUtc = nowUtc.ToString("o");
                return default;
            }

            if (last.Kind == DateTimeKind.Unspecified)
                last = DateTime.SpecifyKind(last, DateTimeKind.Utc);
            else
                last = last.ToUniversalTime();

            OfflineWindow window = Calculate(last, nowUtc, reducedRate);
            data.pendingOfflineSeconds += window.effectiveSeconds;
            data.offlineTimestampUtc = nowUtc.ToString("o");
            return window;
        }
    }
}
