using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Bootstrap;
using HarmonyLib;

internal static class LocalizationValidation
{
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private static Type pluginType, localizationType, managerEntryType;
    private static int checks;
    private static object boundPlugin;
    private static int rebuilds;
    private static readonly string[] RuPacks = { "Символы", "Контур", "Плашки", "Галочка в круге", "Маленькая галочка", "Оригинал" };
    private static readonly string[] EnPacks = { "Symbols", "Outline", "Badges", "Circle Check", "Small Check", "Original" };
    private static readonly string[] Keys =
    {
        "01 Найдено в рейде", "02 Активный квест", "03 Будущий квест · из рейда", "04 Будущий квест · не из рейда",
        "05 Нужно отряду", "06 Уже достаточно", "07 Коллекционер", "08 Выполненные задания у торговцев"
    };

    private static void Require(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }

    private static int Main(string[] args)
    {
        var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        pluginType = assembly.GetType("Ahav4ik.Spt.QuestCheckmarksRedux.Plugin", true);
        localizationType = assembly.GetType("Ahav4ik.Spt.QuestCheckmarksRedux.SettingsLocalization", true);
        managerEntryType = Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("ConfigurationManager.ConfigSettingEntry", true);
        string scratch = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "config-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        typeof(Paths).GetProperty("BepInExConfigPath", Static).GetSetMethod(true).Invoke(null, new[] { Path.Combine(scratch, "core.cfg") });
        try
        {
            TestFresh(Path.Combine(scratch, "fresh.cfg"));
            TestUpgrade(Path.Combine(scratch, "upgrade.cfg"));
            TestLiveRefresh(Path.Combine(scratch, "live.cfg"));
            Console.WriteLine("PASS " + checks + " localization checks against real BepInEx and ConfigurationManager DLLs.");
            return 0;
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }

    private static object Bind(ConfigFile config)
    {
        object localization = Activator.CreateInstance(localizationType, Instance, null, new object[] { config }, null);
        // Binding settings needs no Unity player. Do not construct a MonoBehaviour outside Unity.
        object plugin = FormatterServices.GetUninitializedObject(pluginType);
        typeof(BaseUnityPlugin).GetField("<Config>k__BackingField", Instance).SetValue(plugin, config);
        pluginType.GetField("localization", Instance).SetValue(plugin, localization);
        pluginType.GetField("glyphOptions", Instance).SetValue(plugin, new ConfigEntry<string>[8]);
        pluginType.GetMethod("BindCheckmarkSettings", Instance).Invoke(plugin, null);
        boundPlugin = plugin;
        Require(config.Count == 14, "exactly 14 settings, including the language selector");
        return localization;
    }

    private static ConfigEntry<string> Language(object localization)
    {
        return (ConfigEntry<string>)localizationType.GetField("Language", Instance).GetValue(localization);
    }

    private static void Switch(object localization, string language)
    {
        Language(localization).Value = language;
        localizationType.GetMethod("ApplyLanguage", Instance).Invoke(localization, null);
    }

    private static ConfigEntryBase Entry(ConfigFile config, string section, string key)
    {
        return config[new ConfigDefinition(section, key)];
    }

    private static object ManagerEntry(ConfigEntryBase entry)
    {
        return Activator.CreateInstance(managerEntryType, Instance, null, new object[] { entry, null }, null);
    }

    private static T Read<T>(object entry, string name)
    {
        return (T)managerEntryType.GetProperty(name, Instance).GetValue(entry, null);
    }

    private static void VerifyPresentation(ConfigFile config, bool russian)
    {
        foreach (var pair in config)
        {
            var entry = ManagerEntry(pair.Value);
            string name = Read<string>(entry, "DispName");
            string category = Read<string>(entry, "Category");
            string description = Read<string>(entry, "Description");
            Require(!string.IsNullOrEmpty(description), "every option has a tooltip");
            if (pair.Key.Section == "General")
            {
                Require(name == "Language / Язык", "language selector stays identifiable in both languages");
                continue;
            }
            Require(name.Any(IsCyrillic) == russian, "localized F12 option: " + name);
            Require(category.Any(IsCyrillic) == russian, "localized F12 section: " + category);
            Require(description.Any(IsCyrillic) == russian, "localized F12 tooltip: " + name);
            var choices = Read<object[]>(entry, "AcceptableValues");
            if (pair.Key.Section == "Паки значков")
            {
                Require(choices.Cast<string>().SequenceEqual(russian ? RuPacks : EnPacks), "F12 sees exactly six translated pack options");
                Require((string)Read<object>(entry, "DefaultValue") == (russian ? RuPacks[0] : EnPacks[0]), "localized F12 reset value");
            }
            if (pair.Key.Key == "Стиль галочек")
                Require(choices.Cast<string>().SequenceEqual(russian ? new[] { "Новые галочки", "Исходная форма" } :
                    new[] { "New checkmarks", "Original shape" }), "F12 style choices match selected language");
        }
    }

    private static bool IsCyrillic(char value) { return value >= '\u0400' && value <= '\u04ff'; }

    private static void TestFresh(string path)
    {
        var config = new ConfigFile(path, false);
        object localization = Bind(config);
        Require(Language(localization).Value == "English", "fresh install defaults to English");
        Require((string)Entry(config, "Галочки", "Стиль галочек").BoxedValue == "New checkmarks", "English style by default");
        VerifyPresentation(config, false);
        Switch(localization, "Русский");
        VerifyPresentation(config, true);
        config.Save();
        var reloaded = new ConfigFile(path, false);
        object saved = Bind(reloaded);
        Require(Language(saved).Value == "Русский", "Russian selection survives restart");
        VerifyPresentation(reloaded, true);
        Switch(saved, "English");
        VerifyPresentation(reloaded, false);
        Entry(reloaded, "Паки значков", Keys[0]).BoxedValue = "invalid pack";
        Require((string)Entry(reloaded, "Паки значков", Keys[0]).BoxedValue == "Symbols", "invalid pack falls back in selected language");
        Language(saved).Value = "invalid language";
        Require(Language(saved).Value == "English", "invalid language falls back to English");
        Console.WriteLine("PASS fresh install, English default, complete bilingual F12 metadata, localized dropdowns and saved language.");
    }

    private static void TestUpgrade(string path)
    {
        string fixture = "[Галочки]\nРазрешение галочек = 7.5\nСтиль галочек = Исходная форма\n\n[Паки значков]\n";
        for (int i = 0; i < Keys.Length; i++) fixture += Keys[i] + " = " + RuPacks[i % RuPacks.Length] + "\n";
        fixture += "\n[Положение на предмете]\nПо горизонтали = -37\nПо вертикали = 82\n\n[Награды у торговцев]\nПодменять значки в наградах = true\n";
        File.WriteAllText(path, fixture);
        var config = new ConfigFile(path, false);
        object localization = Bind(config);
        Require(Language(localization).Value == "English", "1.4.0 upgrade defaults to English");
        for (int cycle = 0; cycle < 4; cycle++)
        {
            bool russian = cycle % 2 == 1;
            Switch(localization, russian ? "Русский" : "English");
            VerifyPresentation(config, russian);
            for (int i = 0; i < Keys.Length; i++)
                Require((string)Entry(config, "Паки значков", Keys[i]).BoxedValue == (russian ? RuPacks : EnPacks)[i % 6], "each saved pack survives language switch");
            Require((string)Entry(config, "Галочки", "Стиль галочек").BoxedValue == (russian ? "Исходная форма" : "Original shape"), "source-shape mode survives translation");
            Require((string)Entry(config, "Галочки", "Разрешение галочек").BoxedValue == "7.5", "resolution preserved");
            Require((int)Entry(config, "Положение на предмете", "По горизонтали").BoxedValue == -37 &&
                (int)Entry(config, "Положение на предмете", "По вертикали").BoxedValue == 82, "position preserved");
            Require((bool)Entry(config, "Награды у торговцев", "Подменять значки в наградах").BoxedValue, "reward option preserved");
            config.Save();
            config = new ConfigFile(path, false);
            localization = Bind(config);
        }
        ConfigEntryBase pack = Entry(config, "Паки значков", Keys[0]);
        for (int language = 0; language < 2; language++)
        {
            Switch(localization, language == 0 ? "English" : "Русский");
            for (int i = 0; i < 6; i++)
            foreach (string alias in new[] { RuPacks[i], EnPacks[i] })
            {
                pack.BoxedValue = alias;
                Require((string)pack.BoxedValue == (language == 0 ? EnPacks : RuPacks)[i], "both persisted spellings select the same pack");
                Require((int)localizationType.GetMethod("ChoiceIndex", Static).Invoke(null, new object[] { alias, RuPacks, EnPacks }) == i,
                    "renderer maps both languages to the same geometry");
            }
            pack.BoxedValue = pack.DefaultValue;
            Require((string)pack.BoxedValue == (language == 0 ? "Symbols" : "Символы"), "native reset works in both languages");
        }
        foreach (string value in new[] { "Новые галочки", "New checkmarks", "Исходная форма", "Original shape" })
            Require((bool)pluginType.GetMethod("IsRedrawnStyle", Static).Invoke(null, new object[] { value }) ==
                (value == "Новые галочки" || value == "New checkmarks"), "renderer preserves style semantics in either language");
        Console.WriteLine("PASS 1.4.0 config upgrade, all eight pack selections, both style modes, repeated switches/reloads and native resets.");
    }

    private static void TestLiveRefresh(string path)
    {
        object localization = Bind(new ConfigFile(path, false));
        object plugin = boundPlugin;
        var handler = (EventHandler)Delegate.CreateDelegate(typeof(EventHandler), plugin, pluginType.GetMethod("LanguageChanged", Instance));
        Language(localization).SettingChanged += handler;
        const string guid = "com.bepis.bepinex.configurationmanager";
        var info = new PluginInfo();
        typeof(PluginInfo).GetProperty("Instance", Instance).GetSetMethod(true).Invoke(info,
            new[] { FormatterServices.GetUninitializedObject(managerEntryType.Assembly.GetType("ConfigurationManager.ConfigurationManager", true)) });
        PluginInfo previous;
        Chainloader.PluginInfos.TryGetValue(guid, out previous);
        Chainloader.PluginInfos[guid] = info;
        var patcher = new Harmony("redux.tests.language-refresh");
        try
        {
            // Intercept the real manager's rebuild entry point: its Unity object enumeration needs a running player.
            var rebuild = info.Instance.GetType().GetMethod("BuildSettingList", Type.EmptyTypes);
            patcher.Patch(rebuild, prefix: new HarmonyMethod(typeof(LocalizationValidation), "CountRebuild"));
            Language(localization).Value = "Русский";
            Require(rebuilds == 0, "changing language during OnGUI does not rebuild immediately");
            Require((int)pluginType.GetField("languagePending", Instance).GetValue(plugin) == 1, "language change queues a main-thread refresh");
            pluginType.GetMethod("LateUpdate", Instance).Invoke(plugin, null);
            Require(rebuilds == 1, "LateUpdate invokes the actual ConfigurationManager rebuild entry point");
            Require((int)pluginType.GetField("languagePending", Instance).GetValue(plugin) == 0, "queued refresh consumed once");
            var config = ((BaseUnityPlugin)plugin).Config;
            VerifyPresentation(config, true);
            pluginType.GetMethod("LateUpdate", Instance).Invoke(plugin, null);
            Require(rebuilds == 1, "no repeated rebuild without a new language change");
            Language(localization).Value = "English";
            pluginType.GetMethod("LateUpdate", Instance).Invoke(plugin, null);
            Require(rebuilds == 2, "second language change rebuilds again");
            VerifyPresentation(config, false);
        }
        finally
        {
            Language(localization).SettingChanged -= handler;
            patcher.UnpatchSelf();
            if (previous == null) Chainloader.PluginInfos.Remove(guid);
            else Chainloader.PluginInfos[guid] = previous;
        }
        Console.WriteLine("PASS language change queues one refresh outside OnGUI and calls the real ConfigurationManager rebuild entry point.");
    }

    private static bool CountRebuild() { rebuilds++; return false; }
}
