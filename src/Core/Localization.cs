using System;
using System.Globalization;
using System.IO;
using System.Text;

internal static class I18n
{
    private static string _configuredMode = "auto";
    private static string _activeLang = "zh";
    private static bool _cliOverride = false;

    public static string ConfiguredMode { get { return _configuredMode; } }
    public static string ActiveLang { get { return _activeLang; } }
    public static bool IsEnglish { get { return string.Equals(_activeLang, "en", StringComparison.OrdinalIgnoreCase); } }

    public static string ResolveConfigPath(string explicitPath)
    {
        if (!string.IsNullOrEmpty(explicitPath)) return explicitPath;
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            string direct = Path.Combine(baseDir, "position.cfg");
            if (File.Exists(direct)) return direct;
            DirectoryInfo parent = Directory.GetParent(baseDir);
            if (parent != null)
            {
                string parentCfg = Path.Combine(parent.FullName, "position.cfg");
                if (File.Exists(parentCfg)) return parentCfg;
            }
            return direct;
        }
        catch
        {
            return null;
        }
    }

    public static void Init(string[] args, string configPath = null)
    {
        _cliOverride = false;
        string cfgLang = ReadLangFromConfig(ResolveConfigPath(configPath));
        SetMode(!string.IsNullOrEmpty(cfgLang) ? cfgLang : "auto");

        if (args != null)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;
                if (a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                {
                    _cliOverride = true;
                    SetMode(a.Substring(7));
                }
                else if (string.Equals(a, "--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    _cliOverride = true;
                    SetMode(args[i + 1]);
                    i++;
                }
            }
        }
    }

    public static void ReloadFromConfig(string configPath = null)
    {
        if (_cliOverride) return;
        string cfgLang = ReadLangFromConfig(ResolveConfigPath(configPath));
        SetMode(!string.IsNullOrEmpty(cfgLang) ? cfgLang : "auto");
    }

    public static void SetModeFromConfig(string mode)
    {
        if (_cliOverride) return;
        SetMode(mode);
    }

    public static void SetMode(string mode)
    {
        string normalized = "auto";
        if (!string.IsNullOrWhiteSpace(mode))
        {
            string m = mode.Trim().ToLowerInvariant();
            if (m == "zh" || m == "zh-cn" || m == "zh-hans") normalized = "zh";
            else if (m == "en" || m.StartsWith("en-")) normalized = "en";
            else normalized = "auto";
        }
        _configuredMode = normalized;
        if (_configuredMode == "auto")
        {
            string ui = "";
            try { ui = CultureInfo.CurrentUICulture.Name ?? ""; } catch { }
            _activeLang = ui.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "en";
        }
        else
        {
            _activeLang = _configuredMode;
        }
    }

    public static string T(string zh, string en)
    {
        return IsEnglish ? en : zh;
    }

    public static string DefaultCaptionTargetLang()
    {
        return IsEnglish ? "en" : "zh";
    }

    private static string ReadLangFromConfig(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("Lang=", StringComparison.OrdinalIgnoreCase))
                {
                    return line.Substring(5).Trim();
                }
            }
        }
        catch
        {
        }
        return null;
    }
}
