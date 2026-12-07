using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HallownestWayfinder.Tests
{
    public sealed class CasualMainStoryTests
    {
        private static readonly string[] DismissedCompass = { "ms08_compass" };

        [Fact]
        public void CasualMainStoryRouteIsSaveCompletionAndHasValidScenes()
        {
            RoutePlan casual = RouteCatalog.Routes.Single(route => route.Id == "main_story_casual");
            SequentialGameState emptyState = new SequentialGameState();

            Assert.True(casual.IsSaveCompletion);
            Assert.Equal(27, casual.Steps.Count);

            foreach (RouteStep step in casual.Steps)
            {
                string? targetScene = step.GetTargetScene(emptyState);
                Assert.False(string.IsNullOrEmpty(targetScene),
                    $"Step '{step.Id}' is missing a target scene.");
                Assert.True(VanillaRouteGraph.ContainsScene(targetScene),
                    $"Step '{step.Id}' target scene '{targetScene}' is not in VanillaRouteGraph.");
            }
        }

        [Fact]
        public void CasualMainStorySequentialPlaythroughSatisfiesPrerequisitesAndGraphPaths()
        {
            RoutePlan casual = RouteCatalog.Routes.Single(route => route.Id == "main_story_casual");
            SequentialGameState state = new SequentialGameState();
            string currentScene = "Tutorial_01";

            for (int expectedIndex = 0; expectedIndex < casual.Steps.Count; expectedIndex++)
            {
                RouteStep step = casual.Steps[expectedIndex];
                VanillaRouteGraph.SetGameState(state);

                int nextIndex = SaveCompletionAnalyzer.FindNextStep(
                    casual.Steps, Array.Empty<string>(), state);
                Assert.Equal(expectedIndex, nextIndex);
                Assert.True(SaveCompletionAnalyzer.IsAvailable(step, state),
                    $"Step '{step.Id}' prerequisites were not satisfied in sequential progression.");

                string? targetScene = step.GetTargetScene(state);
                Assert.False(string.IsNullOrEmpty(targetScene));
                if (!string.Equals(currentScene, targetScene, StringComparison.Ordinal))
                {
                    Assert.True(VanillaRouteGraph.TryGetNextDoor(currentScene, targetScene, out string? door),
                        $"No path found from '{currentScene}' to '{targetScene}' for step '{step.Id}'.");
                    Assert.False(string.IsNullOrEmpty(door));
                }

                ApplyStepCompletion(step, state);
                Assert.True(step.IsComplete(state),
                    $"Step '{step.Id}' did not evaluate as complete after applying its completion condition.");
                currentScene = targetScene!;
            }

            Assert.Equal(-1, SaveCompletionAnalyzer.FindNextStep(
                casual.Steps, Array.Empty<string>(), state));
        }

        [Fact]
        public void CasualMainStoryAutomaticallySkipsOutOfOrderProgress()
        {
            RoutePlan casual = RouteCatalog.Routes.Single(route => route.Id == "main_story_casual");
            SequentialGameState state = new SequentialGameState();

            // Simulate a player who explored Dirtmouth/Crossroads/Greenpath freely before using the guide.
            state.VisitedScenes.Add("Town");
            state.Bools["openedCrossroads"] = true;
            state.Bools["killedBigFly"] = true;
            state.Bools["slyRescued"] = true;
            state.Bools["killedFalseKnight"] = true;
            state.Bools["hasSpell"] = true;
            state.Bools["hasDash"] = true;

            int nextIndex = SaveCompletionAnalyzer.FindNextStep(
                casual.Steps, Array.Empty<string>(), state);

            Assert.True(nextIndex >= 0);
            Assert.Equal("ms08_compass", casual.Steps[nextIndex].Id);

            int skippedIndex = SaveCompletionAnalyzer.FindNextStep(
                casual.Steps, DismissedCompass, state);
            Assert.Equal("ms09_mantis_claw", casual.Steps[skippedIndex].Id);
        }

        [Fact]
        public void RouteToggleSwitchesBetweenCasualMainStoryAnd112Completion()
        {
            string[] routeIds = RouteCatalog.Routes.Select(route => route.Id).ToArray();
            int completionIndex = Array.IndexOf(routeIds, "completion_112");
            int casualIndex = Array.IndexOf(routeIds, "main_story_casual");
            int speedrunIndex = Array.IndexOf(routeIds, "speedrun_5h");

            Assert.True(completionIndex >= 0);
            Assert.True(casualIndex >= 0);
            Assert.True(speedrunIndex >= 0);

            Assert.Equal(casualIndex, HudTextHelper.NextToggledRouteIndex(routeIds, completionIndex));
            Assert.Equal(completionIndex, HudTextHelper.NextToggledRouteIndex(routeIds, casualIndex));
            Assert.Equal(completionIndex, HudTextHelper.NextToggledRouteIndex(routeIds, speedrunIndex));
        }

        private static void ApplyStepCompletion(RouteStep step, SequentialGameState state)
        {
            RouteCompletion completion = step.Completion;
            if (!string.IsNullOrEmpty(completion.Scene))
            {
                state.VisitedScenes.Add(completion.Scene!);
            }
            if (!string.IsNullOrEmpty(completion.PlayerBool))
            {
                state.Bools[completion.PlayerBool!] = true;
            }
            if (!string.IsNullOrEmpty(completion.PlayerInt))
            {
                state.Ints[completion.PlayerInt!] = Math.Max(
                    state.GetInt(completion.PlayerInt!), completion.Minimum);
            }
        }

        private sealed class SequentialGameState : IGameState
        {
            public Dictionary<string, bool> Bools { get; } =
                new Dictionary<string, bool>(StringComparer.Ordinal);
            public Dictionary<string, int> Ints { get; } =
                new Dictionary<string, int>(StringComparer.Ordinal);
            public HashSet<string> VisitedScenes { get; } =
                new HashSet<string>(StringComparer.Ordinal);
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
            public int GetInt(string field) => Ints.TryGetValue(field, out int value) ? value : 0;
            public bool HasVisitedScene(string scene) => VisitedScenes.Contains(scene);
            public bool HasRescuedGrub(string scene) => false;
        }
    }
}
