namespace ReadMyMsg.Core.Localization;

public static class LanguageFonts
{
    public static string? For(string language) => language switch
    {
        "ja" => "Yu Gothic UI, Meiryo UI, Hiragino Sans, Noto Sans CJK JP, Noto Sans JP, Source Han Sans JP",
        "zh_Hans" => "Microsoft YaHei UI, PingFang SC, Noto Sans CJK SC, Noto Sans SC, Source Han Sans SC",
        _ => null,
    };

    public static string HtmlLanguage(string language) => language.Replace('_', '-');
}
