// ScreenPinNotes - a desktop sticky notes app for Windows 11
// Copyright (C) 2026 umineko73
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, version 3 of the License.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.IO;
using ScreenPinNotes.Services;

namespace ScreenPinNotes.Tests;

public class LocalizationServiceTests
{
    [Theory]
    [InlineData("ja", "はい")]
    [InlineData("ja-JP", "はい")]
    [InlineData("de", "Ja")]
    [InlineData("de-DE", "Ja")]
    [InlineData("de-AT", "Ja")]
    [InlineData("en-US", "Yes")]
    [InlineData("fr", "Yes")]
    public void TranslatesWithParentAndEnglishFallback(string culture, string expected)
        => Assert.Equal(expected, LocalizationService.T("Yes", culture));

    [Fact]
    public void DiscoversCompiledJapaneseResources()
    {
        Assert.Contains(LocalizationService.Languages, language => language.Code == "ja");
        Assert.Contains(LocalizationService.Languages, language => language.Code == "en");
        Assert.Equal("UnknownKey", LocalizationService.T("UnknownKey", "ja"));
    }

    // 見つからないキーはキー名がそのまま返るので、この比較が通れば
    // .resx に実際に載っていることの確認になる。
    [Theory]
    [InlineData("ja", "タイトルバーを隠す")]
    [InlineData("en", "Hide the title bar")]
    public void HideTitleBarIsInTheCatalog(string culture, string expected)
        => Assert.Equal(expected, LocalizationService.T("HideTitleBar", culture));

    [Fact]
    public void ResourcePlaceholdersRemainUsable()
    {
        Assert.Equal("本文 15pt", string.Format(LocalizationService.T("BodySize", "ja"), 15));
        Assert.Equal("Body 15pt", string.Format(LocalizationService.T("BodySize", "en"), 15));
    }

    // 繰り返しリマインダー機能で追加したキー。両方の .resx に実際の文言が
    // 載っていることの確認になる（見つからないキーはキー名がそのまま返る）。
    [Theory]
    [InlineData("FormatItalic", "Italic", "斜体")]
    [InlineData("FormatClear", "Clear formatting", "修飾を削除")]
    [InlineData("OpenLink", "Go to link", "リンクに移動")]
    [InlineData("CopyLink", "Copy link", "リンクをコピー")]
    [InlineData("ReminderRepeat", "Repeat", "繰り返し")]
    [InlineData("ReminderRepeatNone", "Once", "1回のみ")]
    [InlineData("ReminderRepeatDaily", "Every day", "毎日")]
    [InlineData("ReminderRepeatWeekly", "Every week", "毎週")]
    [InlineData("ReminderRepeatMonthly", "Every month", "毎月")]
    [InlineData("ReminderMonthlyHint", "Day of month. Shorter months use their final day.", "毎月の通知日。指定日がない月は月末に通知します。")]
    [InlineData("ReminderWeek1", "1st week", "1週目")]
    [InlineData("ReminderWeek2", "2nd week", "2週目")]
    [InlineData("ReminderWeek3", "3rd week", "3週目")]
    [InlineData("ReminderWeek4", "4th week", "4週目")]
    [InlineData("ReminderWeek5", "5th week", "5週目")]
    [InlineData("ReminderWeeksHint", "A week is the weekday's occurrence in the month (days 1–7 are the 1st week).", "週目は、その曜日が月の何回目かで数えます（1〜7日が1週目）。")]
    [InlineData("ReminderLastDay", "Last day", "最終日")]
    [InlineData("ReminderWindowsNotification", "Windows notification", "Windowsの通知を表示")]
    [InlineData("ReminderShowAlert", "Also open an alert with snooze options", "スヌーズできる通知ウィンドウも開く")]
    [InlineData("ReminderRunningHint",
        "Keep ScreenPinNotes running in the tray. Missed reminders appear once when it resumes. Windows notification settings control banner visibility.",
        "ScreenPinNotesをトレイで起動しておいてください。休止中の通知は復帰後に1回にまとめます。バナー表示はWindowsの通知設定に従います。")]
    [InlineData("ReminderChooseOptions",
        "Select a notification method and at least one weekday for weekly reminders.",
        "通知方法を選択してください。毎週の場合は曜日も1つ以上選択してください。")]
    [InlineData("ReminderFutureRequired", "Select a future date and time.", "未来の日時を指定してください。")]
    public void ReminderRecurrenceStringsAreInTheCatalog(string key, string english, string japanese)
    {
        Assert.Equal(english, LocalizationService.T(key, "en"));
        Assert.Equal(japanese, LocalizationService.T(key, "ja"));
    }

    // タイトルバー非表示の目印を設定画面から変えられるようにしたときのキー。
    [Theory]
    [InlineData("SettingsTitleBarSpine", "Hidden title bar marker", "タイトルバー非表示の目印")]
    [InlineData("SettingsShowTitleBarSpine", "Show a spine on the left side", "左側に帯を出す")]
    [InlineData("SettingsTitleBarSpineWidth", "Spine width", "帯の太さ")]
    [InlineData("SettingsTitleBarSpineStyle", "Spine placement", "帯の位置")]
    [InlineData("SettingsTitleBarSpineStyleInset", "Off the edge", "端から離す")]
    [InlineData("SettingsTitleBarSpineStyleEdge", "Against the edge", "端に付ける")]
    [InlineData("SettingsTitleBarSpineInset", "Gap from the edge", "端からの距離")]
    [InlineData("SettingsTitleBarSpineOnImage", "On an image-only note", "画像だけの付箋")]
    [InlineData("SettingsTitleBarSpineOnImageGutter", "Beside the image", "画像の横に並べる")]
    [InlineData("SettingsTitleBarSpineOnImageOverlay", "Over the image", "画像に重ねる")]
    [InlineData("SettingsTitleBarSpineOnImageHidden", "Hide the spine", "帯を出さない")]
    [InlineData("ImageSizeMenu", "Image size", "画像のサイズ")]
    [InlineData("SettingsNoteCorner", "Corner radius", "角の丸み")]
    [InlineData("SettingsNoteCornerSquare", "Square", "丸めない")]
    [InlineData("SettingsNoteBorder", "Border color", "枠の色")]
    [InlineData("SettingsNoteBorderNone", "None", "なし")]
    [InlineData("SettingsNoteBorderGray", "Gray", "グレー")]
    [InlineData("SettingsNoteBorderNoteColor", "Note color", "付箋の色")]
    [InlineData("SettingsIconColor", "Icon color", "アイコンの色")]
    [InlineData("SettingsMonochromeIcons", "Show in monochrome", "モノクロで表示")]
    public void TitleBarSpineStringsAreInTheCatalog(string key, string english, string japanese)
    {
        Assert.Equal(english, LocalizationService.T(key, "en"));
        Assert.Equal(japanese, LocalizationService.T(key, "ja"));
    }

    [Theory]
    [InlineData("ColorPaletteCustom", "Custom", "カスタム")]
    [InlineData("CustomBackgroundColor", "Background", "背景色")]
    [InlineData("CustomAccentColor", "Accent color", "ポイントカラー")]
    [InlineData("CustomColorEdit", "Edit custom colors...", "カスタム配色を編集...")]
    [InlineData("CustomColorDialogTitle", "Custom colors", "カスタム配色")]
    [InlineData("CustomColorChange", "Change...", "変更...")]
    [InlineData("CustomColorPreviewTitle", "Title", "タイトル")]
    [InlineData("CustomColorPreviewText", "This is how the note will look.", "付箋はこのように表示されます。")]
    [InlineData("CustomAccentColorDisabledTooltip",
        "The accent color is used for the spine shown when the title bar is hidden. Hide the title bar to change it.",
        "ポイントカラーはタイトルバーを隠したときの帯の色です。変更するにはタイトルバーを隠してください。")]
    [InlineData("CustomColorTooltip",
        "Custom colors (the title bar is the background made slightly darker)",
        "カスタム配色（タイトルバーは背景色を少し濃くした色）")]
    public void ColorPaletteStringsAreInTheCatalog(string key, string english, string japanese)
    {
        Assert.Equal(english, LocalizationService.T(key, "en"));
        Assert.Equal(japanese, LocalizationService.T(key, "ja"));
    }

    // 外部ファイルの自動更新・tail 表示で追加したキー。
    [Theory]
    [InlineData("ExternalTailMode",
        "Tail mode (auto-scroll to latest)",
        "tail モード（末尾に自動スクロール）")]
    [InlineData("ExternalTailModeTooltip",
        "Show only the last lines and follow new lines as the file grows. Best for logs.",
        "末尾の行だけを表示し、追記されるたびに自動で最新行までスクロールします。ログの監視に向いています。")]
    [InlineData("ExternalTailModeLineCount", "Showing the last {0} lines", "末尾 {0} 行を表示中")]
    [InlineData("SettingsExternalFiles", "External files", "外部ファイル")]
    [InlineData("SettingsExternalFileMinRefreshInterval",
        "Minimum refresh interval (ms)", "最短更新間隔（ミリ秒）")]
    [InlineData("SettingsExternalFileTailLineCount", "Tail line count", "末尾表示行数")]
    [InlineData("SettingsExternalFileBackgroundCheckInterval",
        "Periodic check interval (ms, 0 = off)", "定期確認の間隔（ミリ秒、0で無効）")]
    public void ExternalFileWatchStringsAreInTheCatalog(string key, string english, string japanese)
    {
        Assert.Equal(english, LocalizationService.T(key, "en"));
        Assert.Equal(japanese, LocalizationService.T(key, "ja"));
    }

    // アイコンピッカーを「よく使うの1列＋詳細」に作り直したときのキー。
    [Theory]
    [InlineData("IconMore", "More icons", "その他のアイコン")]
    [InlineData("IconFewer", "Show fewer", "一覧を閉じる")]
    [InlineData("IconEditFavorites", "Edit favorites", "よく使うを編集")]
    [InlineData("IconEditDone", "Done", "完了")]
    [InlineData("IconFavoritesHint",
        "Click an icon to add it to or remove it from the top row (favorites).",
        "アイコンを押すと、上の列（よく使う）に追加・削除できます。")]
    public void IconPickerStringsAreInTheCatalog(string key, string english, string japanese)
    {
        Assert.Equal(english, LocalizationService.T(key, "en"));
        Assert.Equal(japanese, LocalizationService.T(key, "ja"));
    }

    [Fact]
    public void ExternalNoteFileFilterAcceptsLogFiles()
    {
        Assert.Contains("*.log", LocalizationService.T("ExternalNoteFileFilter", "en"));
        Assert.Contains("*.log", LocalizationService.T("ExternalNoteFileFilter", "ja"));
    }

    [Fact]
    public void DiscoversCompiledGermanResources()
    {
        var german = Assert.Single(LocalizationService.Languages, language => language.Code == "de");
        Assert.Equal("Deutsch", german.NativeName);
        Assert.Equal("Einstellungen", LocalizationService.T("SettingsTitle", "de"));
        Assert.Equal("Text 15 pt", string.Format(LocalizationService.T("BodySize", "de"), 15));
        Assert.Contains("*.log", LocalizationService.T("ExternalNoteFileFilter", "de"));
    }

    // 言語ファイルがすべて英語のキーを漏れなく持ち、書式指定子が一致していることの確認。
    // 新しい言語を追加したときも自動的に対象になる。
    [Fact]
    public void EveryLanguageFileHasAllKeysAndMatchingPlaceholders()
    {
        var resources = FindResourcesDirectory();
        var english = ReadResx(Path.Combine(resources, "Strings.resx"));
        var files = Directory.GetFiles(resources, "Strings.*.resx");
        Assert.Contains(files, f => Path.GetFileName(f) == "Strings.de.resx");
        Assert.Contains(files, f => Path.GetFileName(f) == "Strings.ja.resx");

        foreach (var file in files)
        {
            var translated = ReadResx(file);
            var name = Path.GetFileName(file);
            Assert.True(english.Keys.Except(translated.Keys).Count() == 0,
                $"{name} is missing: {string.Join(", ", english.Keys.Except(translated.Keys))}");
            Assert.True(translated.Keys.Except(english.Keys).Count() == 0,
                $"{name} has unknown keys: {string.Join(", ", translated.Keys.Except(english.Keys))}");
            foreach (var (key, value) in english)
            {
                Assert.True(
                    Placeholders(value).SequenceEqual(Placeholders(translated[key])),
                    $"{name}: placeholders differ for {key}");
                Assert.True(
                    value.Count(c => c == '\n') == translated[key].Count(c => c == '\n'),
                    $"{name}: line breaks differ for {key}");
            }
        }
    }

    private static IEnumerable<string> Placeholders(string text)
        => System.Text.RegularExpressions.Regex.Matches(text, @"\{[^}]*\}").Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal);

    private static Dictionary<string, string> ReadResx(string path)
        => System.Xml.Linq.XDocument.Load(path).Root!.Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => (string?)e.Element("value") ?? "");

    private static string FindResourcesDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ScreenPinNotes.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Resources");
    }
}
