namespace Asmr;

public static class Util
{
    public static string Clock(double t) => TimeSpan.FromSeconds(Math.Max(0, t)).ToString(t >= 3600 ? @"h\:mm\:ss" : @"mm\:ss");
    public static string Duration(double t) => t < 3600 ? $"{(int)t / 60} 分 {(int)t % 60} 秒" : $"{(int)t / 3600} 小时 {(int)t % 3600 / 60} 分";
    public static string Join(params string[] a) => string.Join("   ·   ", a.Where(s => !string.IsNullOrWhiteSpace(s)));
    public static string Norm(string s) => Regex.Replace(s.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ").ToLowerInvariant();
    public static string Natural(string s) => Regex.Replace(s, @"\d+", m => m.Value.PadLeft(12, '0'));
}
