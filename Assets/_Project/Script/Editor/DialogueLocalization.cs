using System.IO;
using System.Linq;
using Core.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public static class DialogueLocalization
{
    const string Folder = "Assets/_Project/Localization";
    const string Source = "Assets/_Project/Script/Editor/Dialogue.csv";

    const string ImportedKey = "DogvsCat.DialogueCsv";   // the sheet's text as last imported, as a hash, on this machine

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredEditMode) ScheduleSetup();
        };
        ScheduleSetup();
    }

    static void ScheduleSetup()
    {
        EditorApplication.delayCall += ImportIfChanged;
    }

    // An edited sheet comes in by itself; while playing, once play stops.
    sealed class SheetWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Contains(Source)) ScheduleSetup();
        }
    }

    static string SheetHash() => Hash128.Compute(File.ReadAllText(Source)).ToString();

    static void ImportIfChanged()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            ScheduleSetup();
            return;
        }
        var collection = LocalizationEditorSettings.GetStringTableCollection(L.DefaultTable);
        if (LocalizationEditorSettings.ActiveLocalizationSettings == null || collection == null ||
            EditorPrefs.GetString(ImportedKey) != SheetHash())
            Import();
    }

    [MenuItem("DogvsCat/Localization/Import Dialogue CSV")]
    static void Import()
    {
        using var reader = File.OpenText(Source);
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project", "Localization");

        if (LocalizationEditorSettings.ActiveLocalizationSettings == null)
        {
            const string path = Folder + "/LocalizationSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                settings.GetStartupLocaleSelectors().Insert(1, new PlayerPrefLocaleSelector());
                AssetDatabase.CreateAsset(settings, path);
            }
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        var locales = new[] { EnsureLocale("en"), EnsureLocale("vi") };
        var collection = LocalizationEditorSettings.GetStringTableCollection(L.DefaultTable)
            ?? LocalizationEditorSettings.CreateStringTableCollection(L.DefaultTable, Folder, locales);
        foreach (var locale in locales)
            if (!collection.ContainsTable(locale.Identifier))
                collection.AddNewTable(locale.Identifier);

        var columns = new CsvColumns[]
        {
            new KeyIdColumns { IncludeSharedComments = false },
            new LocaleColumns { LocaleIdentifier = "en", FieldName = "en", IncludeComments = false },
            new LocaleColumns { LocaleIdentifier = "vi", FieldName = "vi", IncludeComments = false }
        };
        Csv.ImportInto(reader, collection, columns, removeMissingEntries: false);
        collection.SetPreloadTableFlag(true);
        AssetDatabase.SaveAssets();
        EditorPrefs.SetString(ImportedKey, SheetHash());
    }

    static Locale EnsureLocale(string code)
    {
        var locale = LocalizationEditorSettings.GetLocales().FirstOrDefault(item => item.Identifier.Code == code);
        if (locale != null) return locale;
        string path = $"{Folder}/{code}.asset";
        locale = AssetDatabase.LoadAssetAtPath<Locale>(path);
        if (locale == null)
        {
            locale = Locale.CreateLocale(code);
            AssetDatabase.CreateAsset(locale, path);
        }
        LocalizationEditorSettings.AddLocale(locale);
        return locale;
    }
}
