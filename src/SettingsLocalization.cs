using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    // Keep the 1.4.0 config definitions stable. Only their F12 presentation is translated.
    internal sealed class SettingsLocalization
    {
        internal const string English = "English";
        internal const string Russian = "Русский";
        internal readonly ConfigEntry<string> Language;
        private readonly ConfigFile config;
        private readonly List<LocalizedSetting> settings = new List<LocalizedSetting>();
        private bool IsRussian { get { return Language.Value == Russian; } }

        internal SettingsLocalization(ConfigFile config)
        {
            this.config = config;
            Language = config.Bind("General", "Language", English,
                new ConfigDescription("Language for this mod's settings. Applies immediately. / Язык настроек этого мода. Применяется сразу.",
                    new AcceptableValueList<string>(English, Russian),
                    new ConfigurationManagerAttributes
                    {
                        Category = "00 General / Общие", DispName = "Language / Язык",
                        Description = "Language for this mod's settings. Applies immediately. / Язык настроек этого мода. Применяется сразу."
                    }));
        }

        internal ConfigEntry<T> Bind<T>(string section, string key, string englishSection, string englishKey,
            T defaultValue, string englishDescription, string russianDescription, AcceptableValueBase acceptable = null)
        {
            var attributes = new ConfigurationManagerAttributes();
            var entry = config.Bind(section, key, defaultValue,
                new ConfigDescription(englishDescription + "\n" + russianDescription, acceptable, attributes));
            var setting = new LocalizedSetting
            {
                Entry = entry, Attributes = attributes, RussianSection = section, RussianKey = key,
                EnglishSection = englishSection, EnglishKey = englishKey,
                EnglishDescription = englishDescription, RussianDescription = russianDescription,
                Choices = acceptable as LocalizedChoices
            };
            settings.Add(setting);
            Apply(setting);
            return entry;
        }

        internal ConfigEntry<string> BindChoice(string section, string key, string englishSection, string englishKey,
            string[] russianChoices, string[] englishChoices, string englishDescription, string russianDescription)
        {
            return Bind(section, key, englishSection, englishKey, russianChoices[0], englishDescription, russianDescription,
                new LocalizedChoices(this, russianChoices, englishChoices));
        }

        internal void ApplyLanguage()
        {
            foreach (LocalizedSetting setting in settings) Apply(setting);
        }

        private void Apply(LocalizedSetting setting)
        {
            setting.Attributes.Category = IsRussian ? setting.RussianSection : setting.EnglishSection;
            setting.Attributes.DispName = IsRussian ? setting.RussianKey : setting.EnglishKey;
            setting.Attributes.Description = IsRussian ? setting.RussianDescription : setting.EnglishDescription;
            if (setting.Choices != null)
            {
                setting.Entry.BoxedValue = setting.Choices.Clamp(setting.Entry.BoxedValue);
                setting.Attributes.DefaultValue = setting.Choices.Clamp(setting.Entry.DefaultValue);
            }
        }

        internal static int ChoiceIndex(string value, string[] russianChoices, string[] englishChoices)
        {
            int index = Array.IndexOf(russianChoices, value);
            return index >= 0 ? index : Array.IndexOf(englishChoices, value);
        }

        private sealed class LocalizedSetting
        {
            internal ConfigEntryBase Entry;
            internal ConfigurationManagerAttributes Attributes;
            internal string RussianSection, RussianKey, EnglishSection, EnglishKey;
            internal string EnglishDescription, RussianDescription;
            internal LocalizedChoices Choices;
        }

        // Both languages are accepted on disk, including old Russian-only 1.4.0 configs.
        // F12 discovers AcceptableValues by reflection and shows only the selected language.
        private sealed class LocalizedChoices : AcceptableValueBase
        {
            private readonly SettingsLocalization owner;
            private readonly string[] russianChoices, englishChoices;
            public string[] AcceptableValues { get { return owner.IsRussian ? russianChoices : englishChoices; } }

            internal LocalizedChoices(SettingsLocalization owner, string[] russianChoices, string[] englishChoices)
                : base(typeof(string))
            {
                if (russianChoices.Length == 0 || russianChoices.Length != englishChoices.Length)
                    throw new ArgumentException("Localized choices must have matching, non-empty lists.");
                this.owner = owner;
                this.russianChoices = russianChoices;
                this.englishChoices = englishChoices;
            }

            public override object Clamp(object value)
            {
                int index = ChoiceIndex(value as string, russianChoices, englishChoices);
                return AcceptableValues[Math.Max(0, index)];
            }

            public override bool IsValid(object value)
            {
                return ChoiceIndex(value as string, russianChoices, englishChoices) >= 0;
            }

            public override string ToDescriptionString()
            {
                return "# Acceptable values: " + string.Join(", ", englishChoices) +
                    "\n# Также принимаются: " + string.Join(", ", russianChoices);
            }
        }
    }

    // ConfigurationManager reads fields of a tag with this name; no extra DLL dependency.
    internal sealed class ConfigurationManagerAttributes
    {
        public string Category;
        public string DispName;
        public string Description;
        public object DefaultValue;
    }
}
