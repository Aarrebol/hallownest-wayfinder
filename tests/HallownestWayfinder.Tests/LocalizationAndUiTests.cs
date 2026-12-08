using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace HallownestWayfinder.Tests
{
    public sealed class LocalizationAndUiTests
    {
        private static readonly string AssetsDirectory =
            Path.Combine(AppContext.BaseDirectory, "Assets");
        private static readonly char[] Separator = { '|' };
        private static readonly Regex PlaceholderRegex =
            new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        [Fact]
        public void ChineseLocalizationIsValidUtf8WithoutReplacementCharacters()
        {
            string path = Path.Combine(AssetsDirectory, "localization_zh.txt");
            byte[] bytes = File.ReadAllBytes(path);
            UTF8Encoding strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            string decoded = strictUtf8.GetString(bytes);

            Assert.DoesNotContain('\uFFFD', decoded);
            Assert.True(HudTextHelper.ContainsCjk(decoded));
        }

        [Fact]
        public void EveryUiAndStepTranslationIsNonEmptyAndPreservesPlaceholders()
        {
            Dictionary<string, string> enUi = ReadUiEntries("localization_en.txt");
            Dictionary<string, string> ptUi = ReadUiEntries("localization_pt.txt");
            Dictionary<string, string> zhUi = ReadUiEntries("localization_zh.txt");

            foreach (KeyValuePair<string, string> entry in enUi)
            {
                Assert.False(string.IsNullOrWhiteSpace(entry.Value), $"Empty EN UI key '{entry.Key}'.");
                Assert.True(ptUi.TryGetValue(entry.Key, out string? ptVal) && !string.IsNullOrWhiteSpace(ptVal),
                    $"Missing or empty PT UI key '{entry.Key}'.");
                Assert.True(zhUi.TryGetValue(entry.Key, out string? zhVal) && !string.IsNullOrWhiteSpace(zhVal),
                    $"Missing or empty ZH UI key '{entry.Key}'.");

                string[] enPlaceholders = ExtractPlaceholders(entry.Value);
                string[] ptPlaceholders = ExtractPlaceholders(ptVal!);
                string[] zhPlaceholders = ExtractPlaceholders(zhVal!);

                Assert.Equal(enPlaceholders, ptPlaceholders);
                Assert.Equal(enPlaceholders, zhPlaceholders);
            }

            Dictionary<string, (string Title, string Hint)> zhSteps = ReadStepEntries("localization_zh.txt");
            foreach (RoutePlan route in RouteCatalog.Routes)
            {
                foreach (RouteStep step in route.Steps)
                {
                    Assert.True(zhSteps.TryGetValue(step.Id, out (string Title, string Hint) text),
                        $"Missing ZH step '{step.Id}'.");
                    Assert.False(string.IsNullOrWhiteSpace(text.Title), $"Empty ZH title for '{step.Id}'.");
                    Assert.False(string.IsNullOrWhiteSpace(text.Hint), $"Empty ZH hint for '{step.Id}'.");
                    Assert.True(HudTextHelper.ContainsCjk(text.Title),
                        $"ZH title for '{step.Id}' contains no CJK characters: '{text.Title}'.");
                    Assert.True(HudTextHelper.ContainsCjk(text.Hint),
                        $"ZH hint for '{step.Id}' contains no CJK characters: '{text.Hint}'.");
                }
            }
        }

        [Fact]
        public void LanguageResolutionSupportsManualAutomaticAndOsFallback()
        {
            Assert.Equal(ModLanguage.Portuguese,
                LocalizationService.ResolveLanguageFromNames(1, "ZH", "ChineseSimplified"));
            Assert.Equal(ModLanguage.English,
                LocalizationService.ResolveLanguageFromNames(2, "ZH", "ChineseSimplified"));
            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(3, "EN", "English"));

            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(0, "ZH", "English"));
            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(0, "ZH_CN", "English"));
            Assert.Equal(ModLanguage.Portuguese,
                LocalizationService.ResolveLanguageFromNames(0, "PT", "English"));
            Assert.Equal(ModLanguage.Portuguese,
                LocalizationService.ResolveLanguageFromNames(0, "PT_BR", "English"));
            Assert.Equal(ModLanguage.English,
                LocalizationService.ResolveLanguageFromNames(0, "EN", "ChineseSimplified"));

            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(0, null, "ChineseSimplified"));
            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(0, "N", "ChineseSimplified"));
            Assert.Equal(ModLanguage.Portuguese,
                LocalizationService.ResolveLanguageFromNames(0, "N", "Portuguese"));
            Assert.Equal(ModLanguage.SimplifiedChinese,
                LocalizationService.ResolveLanguageFromNames(0, null, "Chinese"));
            Assert.Equal(ModLanguage.Portuguese,
                LocalizationService.ResolveLanguageFromNames(0, null, "Portuguese"));
            Assert.Equal(ModLanguage.English,
                LocalizationService.ResolveLanguageFromNames(0, null, "Japanese"));
        }

        [Fact]
        public void LocalizationServiceSwitchesLanguagesAndFallsBackCleanly()
        {
            LocalizationService.SetLanguage(3);
            Assert.Equal(ModLanguage.SimplifiedChinese, LocalizationService.CurrentLanguage);
            Assert.True(LocalizationService.IsSimplifiedChinese);
            Assert.False(LocalizationService.IsEnglish);
            Assert.Equal("当前路线", LocalizationService.Text("route"));
            Assert.Equal("德特茅斯", LocalizationService.Text("destination.dirtmouth"));
            Assert.Equal("unknown_key_example", LocalizationService.Text("unknown_key_example"));

            RouteStep? dirtmouthTransport = RouteCatalog.Routes
                .Single(route => route.Id == "completion_112")
                .Steps.Single(step => step.Id == "c03_dirtmouth");
            Assert.Equal("乘坐最后的鹿角虫前往德特茅斯", LocalizationService.StepTransport(dirtmouthTransport));

            LocalizationService.SetLanguage(2);
            Assert.Equal(ModLanguage.English, LocalizationService.CurrentLanguage);
            Assert.True(LocalizationService.IsEnglish);
            Assert.Equal("Active route", LocalizationService.Text("route"));
            Assert.Equal("Use the Last Stag to travel to Dirtmouth",
                LocalizationService.StepTransport(dirtmouthTransport));
        }

        [Fact]
        public void CjkWrappingWrapsLongTextAndAvoidsLeadingPunctuation()
        {
            string sample = "在国王山道进入德特茅斯前，跳入带尖刺的下层通道，下劈尖刺前进，打开右侧宝箱即可获得“亡者之怒”。";
            float maxWidth = 100f;
            float Measure(string text) => text.Sum(ch => ch > 127 ? 12f : 7f);

            string wrapped = HudTextHelper.WrapText(sample, maxWidth, Measure);
            string[] lines = wrapped.Split('\n');

            Assert.True(lines.Length > 1);
            foreach (string line in lines)
            {
                Assert.True(Measure(line) <= maxWidth, $"Line exceeded maxWidth: '{line}'");
                Assert.False(string.IsNullOrEmpty(line));
                Assert.DoesNotContain(line[0], "，。、：；！？）】》」』");
            }

            string multiLine = "第一行内容\r\n第二行较长内容测试换行是否保留原始段落";
            string wrappedMulti = HudTextHelper.WrapText(multiLine, 80f, Measure);
            Assert.StartsWith("第一行内容\n", wrappedMulti, StringComparison.Ordinal);
        }

        [Fact]
        public void HudSymbolFallbackReplacesMissingGlyphs()
        {
            HudSymbols allSupported = HudTextHelper.ResolveSymbols(_ => true);
            Assert.Equal("•", allSupported.Bullet);
            Assert.Equal("→", allSupported.Arrow);
            Assert.Equal("◇", allSupported.Diamond);
            Assert.Equal("—", allSupported.EmDash);

            HudSymbols asciiOnly = HudTextHelper.ResolveSymbols(ch => ch < 128);
            Assert.Equal("|", asciiOnly.Bullet);
            Assert.Equal(">", asciiOnly.Arrow);
            Assert.Equal("*", asciiOnly.Diamond);
            Assert.Equal("-", asciiOnly.EmDash);
        }

        [Fact]
        public void PerSaveProgressIsIsolatedBetweenSaveSlots()
        {
            RouteProgress saveOne = new RouteProgress();
            RouteProgress saveTwo = new RouteProgress();

            saveOne.StepByRoute["completion_112"] = 24;
            saveOne.SaveCompletionDismissedStepIds.Add("c04_nail1");

            saveTwo.StepByRoute["completion_112"] = 3;
            saveTwo.StepByRoute["speedrun_5h"] = 12;

            Assert.Equal(24, saveOne.StepByRoute["completion_112"]);
            Assert.Equal(3, saveTwo.StepByRoute["completion_112"]);
            Assert.False(saveOne.StepByRoute.ContainsKey("speedrun_5h"));
            Assert.Empty(saveTwo.SaveCompletionDismissedStepIds);
        }

        [Fact]
        public void AutomaticStepCompletionTracksGameStateTransition()
        {
            RouteStep hornet = RouteCatalog.Routes
                .Single(route => route.Id == "completion_112")
                .Steps.Single(step => step.Id == "hornet");

            TestGameState state = new TestGameState();
            Assert.False(hornet.IsComplete(state));

            state.Bools["hasDash"] = true;
            Assert.True(hornet.IsComplete(state));
        }

        [Fact]
        public void BackgroundOpacityAndShadowAlphaMapAllModes()
        {
            Assert.Equal(0.45f, HudTextHelper.GetBackgroundAlpha(0), 3);
            Assert.Equal(0.20f, HudTextHelper.GetBackgroundAlpha(1), 3);
            Assert.Equal(0.00f, HudTextHelper.GetBackgroundAlpha(2), 3);
            Assert.Equal(0.92f, HudTextHelper.GetBackgroundAlpha(3), 3);
            Assert.Equal(0.45f, HudTextHelper.GetBackgroundAlpha(-1), 3);
            Assert.Equal(0.45f, HudTextHelper.GetBackgroundAlpha(99), 3);

            Assert.Equal(0.65f, HudTextHelper.GetTextShadowAlpha(0.45f), 3);
            Assert.Equal(0.88f, HudTextHelper.GetTextShadowAlpha(0.20f), 3);
            Assert.Equal(0.88f, HudTextHelper.GetTextShadowAlpha(0.00f), 3);
            Assert.Equal(0.00f, HudTextHelper.GetTextShadowAlpha(0.92f), 3);
        }

        [Fact]
        public void ChecklistToggleFoldsAndRestoresLastExpandedMode()
        {
            int lastExpanded = 0;

            int foldedFromDetailed = HudTextHelper.NextToggledChecklistMode(0, ref lastExpanded);
            Assert.Equal(2, foldedFromDetailed);
            Assert.Equal(0, lastExpanded);

            int restoredDetailed = HudTextHelper.NextToggledChecklistMode(foldedFromDetailed, ref lastExpanded);
            Assert.Equal(0, restoredDetailed);

            int foldedFromCompact = HudTextHelper.NextToggledChecklistMode(1, ref lastExpanded);
            Assert.Equal(2, foldedFromCompact);
            Assert.Equal(1, lastExpanded);

            int restoredCompact = HudTextHelper.NextToggledChecklistMode(foldedFromCompact, ref lastExpanded);
            Assert.Equal(1, restoredCompact);
        }

        [Fact]
        public void ManualBacktrackHoldsCompletedStepsAndResumesOnIncompleteStep()
        {
            string? holdKey = "completion_112\nc03_dirtmouth";

            Assert.False(HudTextHelper.ShouldAutoAdvanceStep(
                "completion_112\nc03_dirtmouth", isStepComplete: true, ref holdKey));
            Assert.Equal("completion_112\nc03_dirtmouth", holdKey);

            holdKey = "completion_112\nfuture_unfinished";
            Assert.False(HudTextHelper.ShouldAutoAdvanceStep(
                "completion_112\nfuture_unfinished", isStepComplete: false, ref holdKey));
            Assert.Null(holdKey);

            Assert.True(HudTextHelper.ShouldAutoAdvanceStep(
                "completion_112\nfuture_unfinished", isStepComplete: true, ref holdKey));
        }

        private static Dictionary<string, string> ReadUiEntries(string fileName)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(Path.Combine(AssetsDirectory, fileName), Encoding.UTF8))
            {
                if (!line.StartsWith("@", StringComparison.Ordinal)) continue;
                string[] parts = line.Split(Separator, 2);
                Assert.Equal(2, parts.Length);
                string key = parts[0].Substring(1);
                Assert.False(result.ContainsKey(key), $"Duplicate UI key '{key}' in '{fileName}'.");
                result[key] = parts[1];
            }
            return result;
        }

        private static Dictionary<string, (string Title, string Hint)> ReadStepEntries(string fileName)
        {
            Dictionary<string, (string Title, string Hint)> result =
                new Dictionary<string, (string Title, string Hint)>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(Path.Combine(AssetsDirectory, fileName), Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) ||
                    line.StartsWith("#", StringComparison.Ordinal) ||
                    line.StartsWith("@", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = line.Split(Separator, 3);
                Assert.Equal(3, parts.Length);
                Assert.False(result.ContainsKey(parts[0]), $"Duplicate step key '{parts[0]}' in '{fileName}'.");
                result[parts[0]] = (parts[1], parts[2]);
            }
            return result;
        }

        private static string[] ExtractPlaceholders(string text)
        {
            return PlaceholderRegex.Matches(text)
                .Cast<Match>()
                .Select(match => match.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
        }

        private sealed class TestGameState : IGameState
        {
            public Dictionary<string, bool> Bools { get; } =
                new Dictionary<string, bool>(StringComparer.Ordinal);
            public string SceneName { get; set; } = string.Empty;
            public bool AtBench { get; set; }
            public string RespawnScene { get; set; } = string.Empty;
            public int RelicCount { get; set; }
            public int CompletedPantheons { get; set; }
            public int GrubsCollected { get; set; }
            public int GrubSceneCount { get; set; }
            public int CharmsOwned { get; set; }
            public int MaxHealthBase { get; set; }
            public int SoulReserveMaximum { get; set; }
            public int NailUpgrades { get; set; }
            public int CurrentEssence { get; set; }
            public int SpentEssence { get; set; }

            public bool GetBool(string field) => Bools.TryGetValue(field, out bool value) && value;
            public int GetInt(string field) => 0;
            public bool HasVisitedScene(string scene) => false;
            public bool HasRescuedGrub(string scene) => false;
        }
    }
}
