
using System.Globalization;

namespace Payload;

public sealed class PayloadOptions
{
    public string? FilePath { get; private set; }

    public double Opacity { get; private set; } = 69;
    public double X { get; private set; } = 25;
    public double Y { get; private set; } = 680;
    public double Width { get; private set; } = 1416;
    public double Height { get; private set; } = 365;
    public double FontSize { get; private set; } = 16;

    public string Title { get; private set; } = "Payload";
    public string EncodingName { get; private set; } = "utf8";

    public bool Topmost { get; private set; } = true;
    public bool Bottom { get; private set; }

    public static PayloadOptions Parse(string[] args)
    {
        var options = new PayloadOptions();

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];

            if (arg == "--help" || arg == "-h")
            {
                throw new ArgumentException(GetHelpText());
            }

            if (!arg.StartsWith("--"))
            {
                if (options.FilePath is not null)
                {
                    throw new ArgumentException(
                        "指定できるファイルパスは1つだけです。");
                }

                options.FilePath = arg;
                continue;
            }

            string name = arg;
            string? inlineValue = null;

            int equalIndex = arg.IndexOf('=');

            if (equalIndex >= 0)
            {
                name = arg[..equalIndex];
                inlineValue = arg[(equalIndex + 1)..];
            }

            if (name == "--no-topmost")
            {
                if (inlineValue is not null)
                {
                    throw new ArgumentException(
                        "--no-topmost に値は指定できません。");
                }

                options.Topmost = false;
                continue;
            }

            if (name == "--bottom")
            {
                if (inlineValue is not null)
                {
                    throw new ArgumentException(
                        "--bottom に値は指定できません。");
                }

                options.Bottom = true;
                options.Topmost = false;
                continue;
            }

            string value;

            if (inlineValue is not null)
            {
                value = inlineValue;
            }
            else
            {
                if (i + 1 >= args.Length ||
                    args[i + 1].StartsWith("--"))
                {
                    throw new ArgumentException(
                        $"{name} に値が指定されていません。");
                }

                value = args[++i];
            }

            switch (name)
            {
                case "--opacity":
                    options.Opacity = ParseNumber(name, value, 0, 100);
                    break;

                case "--x":
                    options.X = ParseNumber(name, value, -100000, 100000);
                    break;

                case "--y":
                    options.Y = ParseNumber(name, value, -100000, 100000);
                    break;

                case "--width":
                    options.Width = ParseNumber(name, value, 400, 100000);
                    break;

                case "--height":
                    options.Height = ParseNumber(name, value, 150, 100000);
                    break;

                case "--font-size":
                    options.FontSize = ParseNumber(name, value, 6, 96);
                    break;

                case "--title":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new ArgumentException(
                            "--title に空の文字列は指定できません。");
                    }

                    options.Title = value;
                    break;

                case "--encoding":
                    if (value.Equals("utf8", StringComparison.OrdinalIgnoreCase))
                    {
                        options.EncodingName = "utf8";
                    }
                    else if (value.Equals("sjis", StringComparison.OrdinalIgnoreCase))
                    {
                        options.EncodingName = "sjis";
                    }
                    else
                    {
                        throw new ArgumentException(
                            "--encoding は utf8 または sjis を指定してください。");
                    }

                    break;

                default:
                    throw new ArgumentException(
                        $"不明なオプションです: {name}\n\n{GetHelpText()}");
            }
        }

        return options;
    }

    private static double ParseNumber(
        string name,
        string value,
        double min,
        double max)
    {
        if (!double.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double result) ||
            !double.IsFinite(result) ||
            result < min ||
            result > max)
        {
            throw new ArgumentException(
                $"{name} の値が不正です。範囲: {min}～{max}");
        }

        return result;
    }

    public static string GetHelpText()
    {
        return """
        Payload - Desktop Content Monitor

        使用方法:
          payload [ファイルパス] [オプション]

        オプション:
          --opacity 0-100    背景の不透明度 (初期値: 69)
          --x 数値           X座標 (初期値: 18)
          --y 数値           Y座標 (初期値: 673)
          --width 数値       ウィンドウ幅 (初期値: 1416)
          --height 数値      ウィンドウ高さ (初期値: 365)
          --font-size 数値   文字サイズ (初期値: 14)
          --title 文字列     ウィンドウ名
          --encoding utf8    UTF-8 (初期値)
          --encoding sjis    Shift-JIS
          --no-topmost       最前面表示を解除
          --bottom           最背面表示
          --help             ヘルプ表示

        数値は小数も指定できます。
        """;
    }
}
