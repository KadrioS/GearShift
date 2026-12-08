using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace GearShift.Core.Tests;

// The embedded translation files (src/GearShift/Translations, copied next to the tests). Every
// file must carry English's keys, its $n placeholders and its line breaks, so no language shows a
// raw token or loses the set name a message is about.
public sealed class TranslationFilesTests
{
    // Valheim 1.0.30's language names, as Localization.GetSelectedLanguage returns them.
    private static readonly string[] GameLanguages =
    {
        "Abenaki", "Bulgarian", "Chinese", "Chinese_Trad", "Croatian", "Czech", "Danish", "Dutch", "English",
        "Finnish", "French", "Georgian", "German", "Greek", "Hindi", "Hungarian", "Icelandic", "Italian",
        "Japanese", "Korean", "Latvian", "Lithuanian", "Macedonian", "Norwegian", "Polish",
        "Portuguese_Brazilian", "Portuguese_European", "Romanian", "Russian", "Serbian", "Slovak", "Spanish",
        "Swedish", "Thai", "Turkish", "Ukrainian",
    };

    // Window buttons have a fixed width; a longer label is clipped to its first line.
    private static readonly string[] ButtonKeys =
    {
        "gearshift_button_equip", "gearshift_button_copy", "gearshift_button_rename", "gearshift_button_clear",
    };

    private static readonly Regex Placeholder = new Regex(@"\$\d+");

    private static string Dir => Path.Combine(AppContext.BaseDirectory, "Translations");

    public static IEnumerable<object[]> Languages => GameLanguages.Select(l => new object[] { l });

    [Fact]
    public void Files_AreExactlyTheGamesLanguages()
    {
        string[] files = Directory.GetFiles(Dir, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Select(n => n!)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(GameLanguages.OrderBy(n => n, StringComparer.Ordinal), files);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void File_HasEnglishKeysOnly(string language)
    {
        Dictionary<string, string> english = Load("English");
        Dictionary<string, string> file = Load(language);

        Assert.Empty(english.Keys.Except(file.Keys));
        Assert.Empty(file.Keys.Except(english.Keys));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void File_KeepsEnglishPlaceholdersAndLineBreaks(string language)
    {
        Dictionary<string, string> english = Load("English");
        Dictionary<string, string> file = Load(language);

        foreach (KeyValuePair<string, string> kv in english)
        {
            string value = file[kv.Key];
            Assert.True(Placeholders(kv.Value) == Placeholders(value), language + " " + kv.Key + ": " + value);
            Assert.True(kv.Value.Count(c => c == '\n') == value.Count(c => c == '\n'), language + " " + kv.Key + " line breaks");
        }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void File_HasNoEmptyValue(string language)
    {
        foreach (KeyValuePair<string, string> kv in Load(language))
        {
            Assert.False(string.IsNullOrWhiteSpace(kv.Value), language + " " + kv.Key);
            Assert.Equal(kv.Value.Trim(), kv.Value);
        }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void WindowButtons_AreNoLongerThanTheLongestEnglishOne(string language)
    {
        Dictionary<string, string> english = Load("English");
        Dictionary<string, string> file = Load(language);
        int limit = ButtonKeys.Max(k => english[k].Length);

        foreach (string key in ButtonKeys)
        {
            Assert.True(file[key].Length <= limit, language + " " + key + ": " + file[key]);
        }
    }

    private static string Placeholders(string value)
    {
        return string.Join(",", Placeholder.Matches(value).Select(m => m.Value).OrderBy(p => p, StringComparer.Ordinal));
    }

    private static Dictionary<string, string> Load(string language)
    {
        string json = File.ReadAllText(Path.Combine(Dir, language + ".json"));
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? throw new InvalidOperationException(language + ".json is empty");
    }
}
