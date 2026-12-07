using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace HallownestWayfinder
{
    public enum ModLanguage
    {
        Portuguese = 1,
        English = 2,
        SimplifiedChinese = 3
    }

    public static class LocalizationService
    {
        private sealed class StepTranslation
        {
            public string Title { get; set; } = string.Empty;
            public string Hint { get; set; } = string.Empty;
        }

        private static readonly Dictionary<string, StepTranslation> PortugueseSteps =
            new Dictionary<string, StepTranslation>(StringComparer.Ordinal);
        private static readonly Dictionary<string, StepTranslation> EnglishSteps =
            new Dictionary<string, StepTranslation>(StringComparer.Ordinal);
        private static readonly Dictionary<string, StepTranslation> ChineseSteps =
            new Dictionary<string, StepTranslation>(StringComparer.Ordinal);

        private static readonly Dictionary<string, string> PortugueseUi =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> EnglishUi =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ChineseUi =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly char[] ColumnSeparator = { '|' };

        private static int _languageSetting;
        private static bool _loaded;
        private static ModLanguage _currentLanguage = ModLanguage.English;

        public static void SetLanguage(int language)
        {
            _languageSetting = Math.Max(0, Math.Min(language, 3));
            EnsureLoaded();
            _currentLanguage = _languageSetting == 0
                ? DetectAutomaticLanguage()
                : ResolveLanguageFromNames(_languageSetting, null, null);
        }

        public static void RefreshAutomaticLanguage()
        {
            EnsureLoaded();
            if (_languageSetting == 0)
            {
                _currentLanguage = DetectAutomaticLanguage();
            }
        }

        public static ModLanguage CurrentLanguage => _currentLanguage;
        public static bool IsEnglish => _currentLanguage == ModLanguage.English;
        public static bool IsSimplifiedChinese => _currentLanguage == ModLanguage.SimplifiedChinese;

        public static ModLanguage ResolveLanguage(int setting, Language.LanguageCode? gameLanguage,
            SystemLanguage systemLanguage)
        {
            Language.LanguageCode? normalizedGameLanguage =
                gameLanguage.HasValue && gameLanguage.Value != Language.LanguageCode.N
                    ? gameLanguage
                    : null;
            return ResolveLanguageFromNames(
                setting,
                normalizedGameLanguage?.ToString(),
                normalizedGameLanguage.HasValue ? null : systemLanguage.ToString());
        }

        public static ModLanguage ResolveLanguageFromNames(int setting, string? gameLanguageCode,
            string? systemLanguageName)
        {
            if (setting == 1) return ModLanguage.Portuguese;
            if (setting == 2) return ModLanguage.English;
            if (setting == 3) return ModLanguage.SimplifiedChinese;

            if (!string.IsNullOrEmpty(gameLanguageCode) &&
                !string.Equals(gameLanguageCode, "N", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(gameLanguageCode, "ZH", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(gameLanguageCode, "ZH_CN", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(gameLanguageCode, "ZH_SG", StringComparison.OrdinalIgnoreCase))
                {
                    return ModLanguage.SimplifiedChinese;
                }

                if (string.Equals(gameLanguageCode, "PT", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(gameLanguageCode, "PT_BR", StringComparison.OrdinalIgnoreCase))
                {
                    return ModLanguage.Portuguese;
                }

                return ModLanguage.English;
            }

            if (string.Equals(systemLanguageName, "Chinese", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(systemLanguageName, "ChineseSimplified", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(systemLanguageName, "ChineseTraditional", StringComparison.OrdinalIgnoreCase))
            {
                return ModLanguage.SimplifiedChinese;
            }

            return string.Equals(systemLanguageName, "Portuguese", StringComparison.OrdinalIgnoreCase)
                ? ModLanguage.Portuguese
                : ModLanguage.English;
        }

        private static ModLanguage DetectAutomaticLanguage()
        {
            Language.LanguageCode? gameLanguage = null;
            try
            {
                Language.LanguageCode detected = Language.Language.CurrentLanguage();
                if (detected != Language.LanguageCode.N)
                {
                    gameLanguage = detected;
                }
            }
            catch
            {
                // Fall back to the operating-system language below.
            }

            SystemLanguage systemLanguage = SystemLanguage.English;
            if (!gameLanguage.HasValue)
            {
                try
                {
                    systemLanguage = Application.systemLanguage;
                }
                catch
                {
                    systemLanguage = SystemLanguage.English;
                }
            }

            return ResolveLanguage(0, gameLanguage, systemLanguage);
        }

        public static string Text(string key)
        {
            return Text(key, _currentLanguage);
        }

        public static string Text(string key, ModLanguage language)
        {
            EnsureLoaded();
            Dictionary<string, string> preferred = GetUiDictionary(language);
            if (preferred.TryGetValue(key, out string value) && value.Length > 0) return value;
            if (language != ModLanguage.English &&
                EnglishUi.TryGetValue(key, out value) && value.Length > 0) return value;
            if (language != ModLanguage.Portuguese &&
                PortugueseUi.TryGetValue(key, out value) && value.Length > 0) return value;
            return key;
        }

        public static string RouteName(RoutePlan route)
        {
            string localized = Text("route." + route.Id);
            if (localized != "route." + route.Id) return localized;
            return IsEnglish && !string.IsNullOrEmpty(route.EnglishName) ? route.EnglishName : route.Name;
        }

        public static string StepTitle(RouteStep step)
        {
            return StepTitle(step, _currentLanguage);
        }

        public static string StepTitle(RouteStep step, ModLanguage language)
        {
            EnsureLoaded();
            StepTranslation? translation = FindStepTranslation(step.Id, language);
            return translation != null && translation.Title.Length > 0 ? translation.Title : step.Id;
        }

        public static string StepHint(RouteStep step)
        {
            return StepHint(step, _currentLanguage);
        }

        public static string StepHint(RouteStep step, ModLanguage language)
        {
            EnsureLoaded();
            StepTranslation? translation = FindStepTranslation(step.Id, language);
            return translation != null && translation.Hint.Length > 0 ? translation.Hint : step.Id;
        }

        public static string? StepTransport(RouteStep step)
        {
            string? instruction = step.TransportInstruction;
            if (instruction == null || instruction.Length == 0) return null;
            if (step.Id == "c03_dirtmouth") return Text("last_stag_to_dirtmouth");

            string key = "transport." + step.Id;
            string localized = Text(key);
            return localized != key ? localized : instruction;
        }

        private static StepTranslation? FindStepTranslation(string stepId, ModLanguage language)
        {
            Dictionary<string, StepTranslation> preferred = GetStepDictionary(language);
            if (preferred.TryGetValue(stepId, out StepTranslation value)) return value;
            if (language != ModLanguage.English && EnglishSteps.TryGetValue(stepId, out value)) return value;
            if (language != ModLanguage.Portuguese && PortugueseSteps.TryGetValue(stepId, out value)) return value;
            return null;
        }

        private static Dictionary<string, string> GetUiDictionary(ModLanguage language) =>
            language == ModLanguage.SimplifiedChinese
                ? ChineseUi
                : language == ModLanguage.Portuguese
                    ? PortugueseUi
                    : EnglishUi;

        private static Dictionary<string, StepTranslation> GetStepDictionary(ModLanguage language) =>
            language == ModLanguage.SimplifiedChinese
                ? ChineseSteps
                : language == ModLanguage.Portuguese
                    ? PortugueseSteps
                    : EnglishSteps;

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            Load("HallownestWayfinder.Assets.localization_pt.txt", PortugueseSteps, PortugueseUi);
            Load("HallownestWayfinder.Assets.localization_en.txt", EnglishSteps, EnglishUi);
            Load("HallownestWayfinder.Assets.localization_zh.txt", ChineseSteps, ChineseUi);
        }

        private static void Load(string resourceName,
            Dictionary<string, StepTranslation> steps, Dictionary<string, string> ui)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream? stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null) return;
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line) ||
                            line.StartsWith("#", StringComparison.Ordinal)) continue;
                        string[] columns = line.Split(ColumnSeparator, 3);
                        if (columns.Length >= 2 && columns[0].StartsWith("@", StringComparison.Ordinal))
                        {
                            ui[columns[0].Substring(1)] = columns[1];
                            continue;
                        }
                        if (columns.Length != 3) continue;
                        steps[columns[0]] = new StepTranslation
                        {
                            Title = columns[1],
                            Hint = columns[2]
                        };
                    }
                }
            }
        }
    }
}
