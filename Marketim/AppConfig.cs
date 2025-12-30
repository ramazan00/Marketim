using System;
using System.Globalization;

namespace Marketim
{
    public static class AppConfig
    {
        public static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");
        public static string Money(double v) => v.ToString("N2", TrCulture);
        public static string Money(decimal v) => v.ToString("N2", TrCulture);

        public static string TodayKey() => DateTime.Now.ToString("yyyyMMdd");
        public static string NowDb() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
