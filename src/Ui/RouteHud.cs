using System;
using System.Collections.Generic;
using System.Globalization;
using GlobalEnums;
using UnityEngine;
using UnityEngine.UI;

namespace HallownestWayfinder
{
    public sealed class RouteHud : MonoBehaviour
    {
        private GUIStyle _titleStyle = null!;
        private GUIStyle _bodyStyle = null!;
        private GUIStyle _footerStyle = null!;
        private Texture2D _background = null!;
        private Texture2D _medallion = null!;
        private Texture2D _arrow = null!;
        private Font? _latinFont;
        private Font? _chineseFont;
        private Font? _ownedChineseFont;
        private bool _chineseFontAttempted;
        private ModLanguage? _activeFontLanguage;
        private HudSymbols _symbols = new HudSymbols();
        private int _lastStep = -1;
        private string? _lastRouteId;
        private float _transitionStarted;
        private NavigationResult? _navigation;
        private HudLayout? _layout;
        private string? _waypointMessage;
        private float _waypointMessageUntil;

        private sealed class HudLayout
        {
            public string RouteId = string.Empty;
            public string StepId = string.Empty;
            public int StepIndex;
            public int CompletedSteps;
            public int TotalSteps;
            public int ScreenWidth;
            public int ScreenHeight;
            public int UiSize;
            public int BackgroundOpacity;
            public ModLanguage Language;
            public bool Available;
            public bool Completed;
            public bool HoldingCompletedStep;
            public int NavigationMode;
            public int ChecklistMode;
            public NavigationKind NavigationKind;
            public string NavigationLabel = string.Empty;
            public KeyCode ToggleRouteModeKey;
            public KeyCode ToggleChecklistKey;
            public KeyCode ToggleKey;
            public KeyCode PreviousKey;
            public KeyCode NextKey;
            public bool WaypointRecorderEnabled;
            public KeyCode RecordWaypointKey;
            public bool FreeNavigationEnabled;
            public int FreeNavigationDestination;
            public string FreeNavigationDestinationName = string.Empty;
            public KeyCode ToggleFreeNavigationKey;
            public IGameState? State;
            public float Scale;
            public float Width;
            public float Padding;
            public float ContentWidth;
            public float IconSize;
            public float IconGap;
            public float BodyWidth;
            public float HeadingHeight;
            public float ObjectiveHeight;
            public float HintHeight;
            public float BodyHeight;
            public float NavigationHeight;
            public float ChecklistHeight;
            public float FooterHeight;
            public float PanelHeight;
            public string Heading = string.Empty;
            public string Objective = string.Empty;
            public string Hint = string.Empty;
            public string NavigationText = string.Empty;
            public string? Checklist;
            public string Footer = string.Empty;
            public Texture2D? Icon;
        }

        public HallownestWayfinderMod? Mod { get; set; }

        private void Update()
        {
            HallownestWayfinderMod? mod = Mod;
            if (mod == null) return;

            if (Input.GetKeyDown(mod.GlobalSettings.ToggleRouteModeKey))
            {
                mod.ToggleRouteMode();
                _waypointMessage = string.Format(CultureInfo.InvariantCulture,
                    LocalizationService.Text("route_switched"),
                    LocalizationService.RouteName(mod.CurrentRoute));
                _waypointMessageUntil = Time.unscaledTime + 2.5f;
            }
            if (Input.GetKeyDown(mod.GlobalSettings.ToggleChecklistKey)) mod.ToggleChecklist();
            if (Input.GetKeyDown(mod.GlobalSettings.ToggleHudKey)) mod.ToggleVisibility();
            if (Input.GetKeyDown(mod.GlobalSettings.PreviousStepKey)) mod.PreviousStep();
            if (Input.GetKeyDown(mod.GlobalSettings.NextStepKey)) mod.NextStep();
            if (Input.GetKeyDown(mod.GlobalSettings.ToggleFreeNavigationKey))
                mod.ToggleFreeNavigation();
            if (mod.GlobalSettings.WaypointRecorderEnabled &&
                Input.GetKeyDown(mod.GlobalSettings.RecordWaypointKey))
            {
                WaypointCapture capture = mod.RecordCurrentWaypoint();
                _waypointMessage = capture.Success
                    ? string.Format(CultureInfo.InvariantCulture,
                        LocalizationService.Text("waypoint_copied"),
                        capture.Scene, capture.PointCount)
                    : LocalizationService.Text("waypoint_unavailable");
                _waypointMessageUntil = Time.unscaledTime + 3f;
            }

            if (IsInsideSave()) mod.TryAdvanceAutomatically();

            if (mod.CurrentStepIndex != _lastStep || mod.CurrentRoute.Id != _lastRouteId)
            {
                if (_lastStep >= 0) _transitionStarted = Time.unscaledTime;
                _lastStep = mod.CurrentStepIndex;
                _lastRouteId = mod.CurrentRoute.Id;
            }

            bool freeNavigation = mod.GlobalSettings.FreeNavigationEnabled;
            bool canResolveNavigation = mod.Progress.Visible && IsInsideSave() &&
                mod.GlobalSettings.NavigationMode != 2 &&
                (freeNavigation || mod.HasActiveStep);
            if (!canResolveNavigation)
            {
                _navigation = null;
            }
            else if (freeNavigation)
            {
                FreeNavigationDestination destination = FreeNavigationCatalog.Get(
                    mod.GlobalSettings.FreeNavigationDestination);
                _navigation = RouteNavigation.ResolveDestination(
                    destination.Scene, mod.CurrentGameState);
            }
            else
            {
                _navigation = RouteNavigation.Resolve(mod.CurrentStep,
                    mod.GlobalSettings.NavigationMode == 0, mod.CurrentGameState);
            }
        }

        private void OnGUI()
        {
            HallownestWayfinderMod? mod = Mod;
            if (mod == null || !mod.Progress.Visible || !IsInsideSave()) return;
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();
            if (!mod.HasActiveStep)
            {
                if (mod.IsRouteComplete) DrawCompleted(GetLayout(mod, null));
                return;
            }
            RouteStep? step = mod.CurrentStep;
            if (step == null) return;
            HudLayout layout = GetLayout(mod, step);
            NavigationResult navigation = _navigation.GetValueOrDefault();

            float elapsed = Time.unscaledTime - _transitionStarted;
            float reveal = _transitionStarted <= 0f ? 1f : Mathf.Clamp01(elapsed / 0.28f);
            reveal = reveal * reveal * (3f - 2f * reveal);
            float slide = (1f - reveal) * 24f * layout.Scale;
            float panelY = Mathf.Clamp(18f, 4f, Mathf.Max(4f, Screen.height - layout.PanelHeight - 8f));
            Rect panel = new Rect(Screen.width - layout.Width - 16f + slide, panelY,
                layout.Width, layout.PanelHeight);

            Color previousColor = GUI.color;
            float bgAlpha = HudTextHelper.GetBackgroundAlpha(layout.BackgroundOpacity);
            float shadowAlpha = HudTextHelper.GetTextShadowAlpha(bgAlpha);
            if (bgAlpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, reveal * bgAlpha);
                GUI.DrawTexture(panel, _background);
            }

            if (layout.NavigationHeight > 0f && navigation.ShowArrow)
            {
                GUI.color = new Color(1f, 1f, 1f, reveal);
                float arrowSize = 48f * layout.Scale;
                Rect arrowRect = new Rect(panel.x - arrowSize - 12f * layout.Scale,
                    panel.y + (panel.height - arrowSize) * 0.5f, arrowSize, arrowSize);
                DrawRotatedTexture(arrowRect, _arrow, navigation.Degrees);
            }

            float y = panel.y + 25f * layout.Scale;
            DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                layout.HeadingHeight), layout.Heading, _titleStyle, reveal, shadowAlpha);
            y += layout.HeadingHeight + 9f * layout.Scale;
            if (layout.Icon != null)
            {
                GUI.color = new Color(1f, 1f, 1f, reveal * (bgAlpha <= 0f ? 0.72f : 1f));
                GUI.DrawTexture(new Rect(panel.x + layout.Padding, y, layout.IconSize,
                    layout.IconSize), _medallion, ScaleMode.ScaleToFit, true);
                GUI.color = new Color(1f, 1f, 1f, reveal);
                float inset = 10f * layout.Scale;
                GUI.DrawTexture(new Rect(panel.x + layout.Padding + inset, y + inset,
                    layout.IconSize - inset * 2f, layout.IconSize - inset * 2f),
                    layout.Icon, ScaleMode.ScaleToFit, true);
            }
            float textX = panel.x + layout.Padding + layout.IconSize + layout.IconGap;
            DrawLabel(new Rect(textX, y, layout.BodyWidth, layout.ObjectiveHeight),
                layout.Objective, _bodyStyle, reveal, shadowAlpha);
            DrawLabel(new Rect(textX, y + layout.ObjectiveHeight + 8f * layout.Scale,
                layout.BodyWidth, layout.HintHeight), layout.Hint, _bodyStyle, reveal, shadowAlpha);
            y += layout.BodyHeight + 11f * layout.Scale;
            if (layout.NavigationHeight > 0f)
            {
                DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                    layout.NavigationHeight), layout.NavigationText, _footerStyle, reveal, shadowAlpha);
                y += layout.NavigationHeight + 5f * layout.Scale;
            }
            if (layout.Checklist != null)
            {
                DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                    layout.ChecklistHeight), layout.Checklist, _footerStyle, reveal, shadowAlpha);
                y += layout.ChecklistHeight + 7f * layout.Scale;
            }
            DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                layout.FooterHeight), layout.Footer, _footerStyle, reveal, shadowAlpha);

            if (bgAlpha > 0f && _transitionStarted > 0f && elapsed < 0.65f)
            {
                float glow = Mathf.Sin(elapsed / 0.65f * Mathf.PI) * 0.18f;
                GUI.color = new Color(0.65f, 0.88f, 1f, glow);
                GUI.DrawTexture(new Rect(panel.x + 10f, panel.y + 9f, panel.width - 20f, panel.height - 18f), Texture2D.whiteTexture);
            }
            DrawWaypointMessage(panel, layout, reveal, shadowAlpha);
            GUI.color = previousColor;
        }

        private void DrawCompleted(HudLayout layout)
        {
            NavigationResult navigation = _navigation.GetValueOrDefault();
            float panelY = Mathf.Clamp(18f, 4f, Mathf.Max(4f, Screen.height - layout.PanelHeight - 8f));
            Rect panel = new Rect(Screen.width - layout.Width - 16f, panelY,
                layout.Width, layout.PanelHeight);

            Color previousColor = GUI.color;
            float bgAlpha = HudTextHelper.GetBackgroundAlpha(layout.BackgroundOpacity);
            float shadowAlpha = HudTextHelper.GetTextShadowAlpha(bgAlpha);
            if (bgAlpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, bgAlpha);
                GUI.DrawTexture(panel, _background);
            }
            if (layout.NavigationHeight > 0f && navigation.ShowArrow)
            {
                GUI.color = Color.white;
                float arrowSize = 48f * layout.Scale;
                Rect arrowRect = new Rect(panel.x - arrowSize - 12f * layout.Scale,
                    panel.y + (panel.height - arrowSize) * 0.5f, arrowSize, arrowSize);
                DrawRotatedTexture(arrowRect, _arrow, navigation.Degrees);
            }
            float y = panel.y + 25f * layout.Scale;
            DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                layout.HeadingHeight), layout.Heading, _titleStyle, 1f, shadowAlpha);
            y += layout.HeadingHeight + 14f * layout.Scale;
            DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                layout.ObjectiveHeight), layout.Objective, _bodyStyle, 1f, shadowAlpha);
            y += layout.ObjectiveHeight + 12f * layout.Scale;
            if (layout.NavigationHeight > 0f)
            {
                DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                    layout.NavigationHeight), layout.NavigationText, _footerStyle, 1f, shadowAlpha);
                y += layout.NavigationHeight + 12f * layout.Scale;
            }
            if (layout.Checklist != null)
            {
                DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                    layout.ChecklistHeight), layout.Checklist, _footerStyle, 1f, shadowAlpha);
                y += layout.ChecklistHeight + 12f * layout.Scale;
            }
            DrawLabel(new Rect(panel.x + layout.Padding, y, layout.ContentWidth,
                layout.FooterHeight), layout.Footer, _footerStyle, 1f, shadowAlpha);
            DrawWaypointMessage(panel, layout, 1f, shadowAlpha);
            GUI.color = previousColor;
        }

        private HudLayout GetLayout(HallownestWayfinderMod mod, RouteStep? step)
        {
            LocalizationService.RefreshAutomaticLanguage();
            ModLanguage language = LocalizationService.CurrentLanguage;
            ApplyFontForLanguage(language);

            IGameState? state = mod.CurrentGameState;
            IGameState? layoutState = ShouldShowChecklist(mod) ? state : null;
            NavigationResult navigation = _navigation.GetValueOrDefault();
            bool completed = step == null;
            int currentStep = mod.CurrentStepIndex;
            int completedSteps = mod.CompletedStepCount;
            bool available = mod.CurrentStepIsAvailable;
            bool holdingCompletedStep = mod.IsHoldingCompletedStep;
            HudLayout? cached = _layout;
            if (cached != null && cached.RouteId == mod.CurrentRoute.Id &&
                cached.StepId == (step?.Id ?? string.Empty) && cached.StepIndex == currentStep &&
                cached.CompletedSteps == completedSteps && cached.ScreenWidth == Screen.width &&
                cached.ScreenHeight == Screen.height &&
                cached.UiSize == mod.GlobalSettings.UiSize &&
                cached.BackgroundOpacity == mod.GlobalSettings.BackgroundOpacity &&
                cached.Language == language &&
                cached.Available == available && cached.Completed == completed &&
                cached.HoldingCompletedStep == holdingCompletedStep &&
                cached.NavigationMode == mod.GlobalSettings.NavigationMode &&
                cached.ChecklistMode == mod.GlobalSettings.ChecklistMode &&
                cached.NavigationKind == navigation.Kind && cached.NavigationLabel == navigation.Label &&
                cached.ToggleRouteModeKey == mod.GlobalSettings.ToggleRouteModeKey &&
                cached.ToggleChecklistKey == mod.GlobalSettings.ToggleChecklistKey &&
                cached.ToggleKey == mod.GlobalSettings.ToggleHudKey &&
                cached.PreviousKey == mod.GlobalSettings.PreviousStepKey &&
                cached.NextKey == mod.GlobalSettings.NextStepKey &&
                cached.WaypointRecorderEnabled == mod.GlobalSettings.WaypointRecorderEnabled &&
                cached.RecordWaypointKey == mod.GlobalSettings.RecordWaypointKey &&
                cached.FreeNavigationEnabled == mod.GlobalSettings.FreeNavigationEnabled &&
                cached.FreeNavigationDestination == mod.GlobalSettings.FreeNavigationDestination &&
                cached.ToggleFreeNavigationKey == mod.GlobalSettings.ToggleFreeNavigationKey &&
                ReferenceEquals(cached.State, layoutState))
                return cached;

            HudLayout layout = new HudLayout
            {
                RouteId = mod.CurrentRoute.Id,
                StepId = step?.Id ?? string.Empty,
                StepIndex = currentStep,
                CompletedSteps = completedSteps,
                TotalSteps = mod.CurrentRoute.Steps.Count,
                ScreenWidth = Screen.width,
                ScreenHeight = Screen.height,
                UiSize = mod.GlobalSettings.UiSize,
                BackgroundOpacity = mod.GlobalSettings.BackgroundOpacity,
                Language = language,
                Available = available,
                Completed = completed,
                HoldingCompletedStep = holdingCompletedStep,
                NavigationMode = mod.GlobalSettings.NavigationMode,
                ChecklistMode = mod.GlobalSettings.ChecklistMode,
                NavigationKind = navigation.Kind,
                NavigationLabel = navigation.Label,
                ToggleRouteModeKey = mod.GlobalSettings.ToggleRouteModeKey,
                ToggleChecklistKey = mod.GlobalSettings.ToggleChecklistKey,
                ToggleKey = mod.GlobalSettings.ToggleHudKey,
                PreviousKey = mod.GlobalSettings.PreviousStepKey,
                NextKey = mod.GlobalSettings.NextStepKey,
                WaypointRecorderEnabled = mod.GlobalSettings.WaypointRecorderEnabled,
                RecordWaypointKey = mod.GlobalSettings.RecordWaypointKey,
                FreeNavigationEnabled = mod.GlobalSettings.FreeNavigationEnabled,
                FreeNavigationDestination = mod.GlobalSettings.FreeNavigationDestination,
                ToggleFreeNavigationKey = mod.GlobalSettings.ToggleFreeNavigationKey,
                State = layoutState
            };
            layout.FreeNavigationDestinationName = FreeNavigationCatalog.Name(
                FreeNavigationCatalog.Get(layout.FreeNavigationDestination));

            bool isChinese = language == ModLanguage.SimplifiedChinese;
            layout.Scale = layout.UiSize == 0 ? 0.78f : layout.UiSize == 2 ? 1.22f : 1f;
            _titleStyle.fontSize = Mathf.RoundToInt((isChinese ? 15f : 14f) * layout.Scale);
            _bodyStyle.fontSize = Mathf.RoundToInt((completed ? 18f : 16f) * layout.Scale);
            _footerStyle.fontSize = Mathf.RoundToInt((isChinese ? 13f : 12f) * layout.Scale);
            float widthRatio = isChinese ? 0.32f : 0.30f;
            float minWidth = isChinese ? 320f : 300f;
            float maxWidth = isChinese ? 700f : 680f;
            layout.Width = Mathf.Min(Mathf.Clamp(Screen.width * widthRatio * layout.Scale,
                minWidth, maxWidth), Screen.width - 32f);
            layout.Padding = 34f * layout.Scale;
            layout.ContentWidth = layout.Width - layout.Padding * 2f;

            string separator = "  " + _symbols.Bullet + "  ";
            string rawHeading = (isChinese
                ? LocalizationService.RouteName(mod.CurrentRoute)
                : LocalizationService.RouteName(mod.CurrentRoute).ToUpperInvariant()) +
                separator + (mod.IsSaveCompletion ? completedSteps : completed ? layout.TotalSteps : currentStep + 1) +
                "/" + layout.TotalSteps;
            layout.Heading = WrapIfNeeded(rawHeading, _titleStyle, layout.ContentWidth, isChinese);

            string? rawChecklist = ShouldShowChecklist(mod) && state != null
                ? CompletionChecklist.Format(state, mod.GlobalSettings.ChecklistMode == 0)
                : null;
            if (rawChecklist != null)
            {
                if (_symbols.Bullet != "•") rawChecklist = rawChecklist.Replace("•", _symbols.Bullet);
                layout.Checklist = WrapIfNeeded(rawChecklist, _footerStyle, layout.ContentWidth, isChinese);
            }

            string rawFooter = Action(
                mod.CurrentRoute.Id == "completion_112" ? "switch_to_main_story" : "switch_to_112",
                layout.ToggleRouteModeKey) + separator;
            if (RouteSupportsChecklist(mod))
            {
                rawFooter += Action(layout.ChecklistMode == 2 ? "expand_checklist" : "fold_checklist",
                    layout.ToggleChecklistKey) + separator;
            }
            rawFooter += Action("hide", layout.ToggleKey);
            if (layout.WaypointRecorderEnabled)
                rawFooter += separator + Action("record_waypoint", layout.RecordWaypointKey);
            if (layout.FreeNavigationEnabled)
                rawFooter += separator + Action("stop_free_navigation",
                    layout.ToggleFreeNavigationKey);

            bool navigationVisible = layout.NavigationMode != 2 && _navigation.HasValue;
            if (navigationVisible)
            {
                string rawNavigation = layout.FreeNavigationEnabled
                    ? _symbols.Diamond + " " + string.Format(CultureInfo.InvariantCulture,
                        LocalizationService.Text("free_navigation_active"),
                        layout.FreeNavigationDestinationName) + separator + navigation.Label
                    : navigation.Kind == NavigationKind.Precise
                        ? _symbols.Diamond + " " + LocalizationService.Text("navigation") + " " + navigation.Label
                        : navigation.Kind == NavigationKind.Transport || navigation.Kind == NavigationKind.Arrived
                            ? _symbols.Diamond + " " + navigation.Label
                            : navigation.Kind == NavigationKind.Unmapped
                                ? _symbols.Diamond + " " + LocalizationService.Text("smart_unmapped")
                                : _symbols.Diamond + " " + LocalizationService.Text("arrow_approximate");
                if (_symbols.EmDash != "—") rawNavigation = rawNavigation.Replace("—", _symbols.EmDash);
                layout.NavigationText = WrapIfNeeded(rawNavigation, _footerStyle, layout.ContentWidth, isChinese);
            }

            float lineSafety = isChinese ? 2f * layout.Scale : 0f;

            if (completed)
            {
                layout.Objective = WrapIfNeeded(LocalizationService.Text("route_completed"),
                    _bodyStyle, layout.ContentWidth, isChinese);
                layout.Footer = WrapIfNeeded(rawFooter, _footerStyle, layout.ContentWidth, isChinese);
                layout.HeadingHeight = MeasureHeight(_titleStyle, layout.Heading, layout.ContentWidth, lineSafety);
                layout.ObjectiveHeight = MeasureHeight(_bodyStyle, layout.Objective, layout.ContentWidth, lineSafety);
                layout.ChecklistHeight = layout.Checklist == null ? 0f :
                    MeasureHeight(_footerStyle, layout.Checklist, layout.ContentWidth, lineSafety);
                layout.NavigationHeight = navigationVisible
                    ? MeasureHeight(_footerStyle, layout.NavigationText, layout.ContentWidth, lineSafety)
                    : 0f;
                layout.FooterHeight = MeasureHeight(_footerStyle, layout.Footer, layout.ContentWidth, lineSafety);
                layout.PanelHeight = 25f * layout.Scale + layout.HeadingHeight + 14f * layout.Scale +
                    layout.ObjectiveHeight + 12f * layout.Scale +
                    (layout.NavigationHeight > 0f ? layout.NavigationHeight + 12f * layout.Scale : 0f) +
                    (layout.ChecklistHeight > 0f ? layout.ChecklistHeight + 12f * layout.Scale : 0f) +
                    layout.FooterHeight + 25f * layout.Scale;
                _layout = layout;
                return layout;
            }

            string rawObjective = (step!.SkippableInRoute
                ? LocalizationService.Text("optional") + " " : string.Empty) +
                LocalizationService.StepTitle(step);
            string rawHint = _symbols.Arrow + " " + LocalizationService.StepHint(step);
            string back = Action("back", layout.PreviousKey);
            string hide = rawFooter;
            if (mod.IsSaveCompletion)
            {
                rawFooter = (available
                    ? LocalizationService.Text("save_analyzed")
                    : LocalizationService.Text("prerequisites_missing")) +
                    separator + Action("later", layout.NextKey) +
                    separator + back + separator + hide;
            }
            else if (layout.HoldingCompletedStep)
            {
                rawFooter = LocalizationService.Text("step_completed_review") +
                    separator + Action("resume_progress", layout.NextKey) +
                    separator + back + separator + hide;
            }
            else if (step.IsAutomaticallyTracked)
            {
                rawFooter = LocalizationService.Text("automatic_progress") +
                    (step.SkippableInRoute ? separator + Action("skip", layout.NextKey) : string.Empty) +
                    separator + back + separator + hide;
            }
            else
            {
                rawFooter = Action("complete", layout.NextKey) +
                    separator + back + separator + hide;
            }

            layout.Icon = IconLoader.Get(step.Icon);
            layout.IconSize = layout.Icon == null ? 0f : 78f * layout.Scale;
            layout.IconGap = layout.Icon == null ? 0f : 12f * layout.Scale;
            layout.BodyWidth = layout.ContentWidth - layout.IconSize - layout.IconGap;

            layout.Objective = WrapIfNeeded(rawObjective, _bodyStyle, layout.BodyWidth, isChinese);
            layout.Hint = WrapIfNeeded(rawHint, _bodyStyle, layout.BodyWidth, isChinese);
            layout.Footer = WrapIfNeeded(rawFooter, _footerStyle, layout.ContentWidth, isChinese);

            layout.HeadingHeight = MeasureHeight(_titleStyle, layout.Heading, layout.ContentWidth, lineSafety);
            layout.ObjectiveHeight = MeasureHeight(_bodyStyle, layout.Objective, layout.BodyWidth, lineSafety);
            layout.HintHeight = MeasureHeight(_bodyStyle, layout.Hint, layout.BodyWidth, lineSafety);
            layout.FooterHeight = MeasureHeight(_footerStyle, layout.Footer, layout.ContentWidth, lineSafety);
            layout.BodyHeight = Mathf.Max(layout.IconSize,
                layout.ObjectiveHeight + 8f * layout.Scale + layout.HintHeight);
            layout.NavigationHeight = navigationVisible
                ? MeasureHeight(_footerStyle, layout.NavigationText, layout.ContentWidth, lineSafety)
                : 0f;
            layout.ChecklistHeight = layout.Checklist == null ? 0f :
                MeasureHeight(_footerStyle, layout.Checklist, layout.ContentWidth, lineSafety);
            layout.PanelHeight = 25f * layout.Scale + layout.HeadingHeight + 9f * layout.Scale +
                layout.BodyHeight + 13f * layout.Scale + layout.NavigationHeight +
                (layout.NavigationHeight > 0f ? 5f * layout.Scale : 0f) + layout.ChecklistHeight +
                (layout.ChecklistHeight > 0f ? 7f * layout.Scale : 0f) +
                layout.FooterHeight + 25f * layout.Scale;
            _layout = layout;
            return layout;
        }

        private static string WrapIfNeeded(string text, GUIStyle style, float maxWidth, bool isChinese)
        {
            if (!isChinese && !HudTextHelper.ContainsCjk(text)) return text;
            return HudTextHelper.WrapText(text, maxWidth,
                segment => style.CalcSize(new GUIContent(segment)).x);
        }

        private static float MeasureHeight(GUIStyle style, string text, float width, float safety) =>
            style.CalcHeight(new GUIContent(text), width) + safety;

        private static bool RouteSupportsChecklist(HallownestWayfinderMod mod) =>
            mod.CurrentRoute.Id == "completion_112" || mod.CurrentRoute.Id == "save_completion";

        private static bool ShouldShowChecklist(HallownestWayfinderMod mod) =>
            mod.GlobalSettings.ChecklistMode != 2 && RouteSupportsChecklist(mod);

        private static string Action(string key, KeyCode binding) =>
            string.Format(CultureInfo.InvariantCulture, LocalizationService.Text(key),
                HallownestWayfinderMod.KeyName(binding));

        private static void DrawLabel(Rect rect, string text, GUIStyle style, float reveal, float shadowAlpha)
        {
            if (shadowAlpha > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, reveal * shadowAlpha);
                GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            }
            GUI.color = new Color(1f, 1f, 1f, reveal);
            GUI.Label(rect, text, style);
        }

        private void DrawWaypointMessage(Rect panel, HudLayout layout, float reveal, float shadowAlpha)
        {
            if (string.IsNullOrEmpty(_waypointMessage) ||
                Time.unscaledTime > _waypointMessageUntil) return;

            string message = _symbols.Diamond + " " + _waypointMessage;
            if (_symbols.Bullet != "•") message = message.Replace("•", _symbols.Bullet);
            DrawLabel(new Rect(panel.x + layout.Padding,
                panel.yMax + 4f * layout.Scale, layout.ContentWidth, 28f * layout.Scale),
                message, _footerStyle, reveal, shadowAlpha);
        }

        private static void DrawRotatedTexture(Rect destination, Texture2D texture, float degrees)
        {
            if (texture == null) return;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees, destination.center);
            GUI.DrawTexture(destination, texture, ScaleMode.ScaleToFit, true);
            GUI.matrix = previousMatrix;
        }

        private static bool IsInsideSave()
        {
            if (GameManager.instance == null || HeroController.instance == null) return false;

            GameState state = GameManager.instance.gameState;
            return state != GameState.MAIN_MENU && state != GameState.INACTIVE;
        }

        private void EnsureStyles()
        {
            if (_background != null) return;

            _background = new Texture2D(2, 2);
            _background.SetPixel(0, 0, new Color(0.015f, 0.025f, 0.05f, 1f));
            _background.SetPixel(1, 0, new Color(0.015f, 0.025f, 0.05f, 1f));
            _background.SetPixel(0, 1, new Color(0.055f, 0.09f, 0.14f, 1f));
            _background.SetPixel(1, 1, new Color(0.055f, 0.09f, 0.14f, 1f));
            _background.Apply();
            _medallion = CreateMedallion(96);
            _arrow = CreateArrow(96);

            _latinFont = FindGameFont();

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(0.55f, 0.82f, 0.95f) }
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _footerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.68f, 0.7f, 0.74f) }
            };

            ApplyFontForLanguage(LocalizationService.CurrentLanguage);
        }

        private void ApplyFontForLanguage(ModLanguage language)
        {
            if (_titleStyle == null || _activeFontLanguage == language) return;
            _activeFontLanguage = language;

            Font? targetFont = language == ModLanguage.SimplifiedChinese
                ? GetOrResolveChineseFont()
                : _latinFont;

            Font? resolved = targetFont ?? GUI.skin.font;
            _titleStyle.font = resolved;
            _bodyStyle.font = resolved;
            _footerStyle.font = resolved;
            _symbols = HudTextHelper.ResolveSymbols(ch => CanRenderChar(resolved, ch));
        }

        private Font? GetOrResolveChineseFont()
        {
            if (_chineseFontAttempted) return _chineseFont;
            _chineseFontAttempted = true;

            _chineseFont = FindLoadedChineseFont() ?? CreateOsChineseFont();
            return _chineseFont;
        }

        private static Font? FindLoadedChineseFont()
        {
            List<Font> candidates = new List<Font>();
            foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (font != null && !candidates.Contains(font)) candidates.Add(font);
            }
            foreach (Text uiText in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (uiText != null && uiText.font != null && !candidates.Contains(uiText.font))
                    candidates.Add(uiText.font);
            }

            Font? fallbackMatch = null;
            foreach (Font font in candidates)
            {
                if (!SupportsChineseAndAscii(font)) continue;
                if (HudTextHelper.IsLikelyChineseFontName(font.name)) return font;
                if (fallbackMatch == null) fallbackMatch = font;
            }
            return fallbackMatch;
        }

        private Font? CreateOsChineseFont()
        {
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed == null || installed.Length == 0) return null;

                HashSet<string> available = new HashSet<string>(installed, StringComparer.OrdinalIgnoreCase);
                List<string> ordered = new List<string>();
                foreach (string preferred in HudTextHelper.PreferredOsChineseFonts)
                {
                    if (available.Contains(preferred)) ordered.Add(preferred);
                }
                if (ordered.Count == 0) return null;

                foreach (string symbolFont in HudTextHelper.SymbolFallbackFonts)
                {
                    if (available.Contains(symbolFont) && !ordered.Contains(symbolFont))
                        ordered.Add(symbolFont);
                }

                Font created = Font.CreateDynamicFontFromOSFont(ordered.ToArray(), 16);
                if (created != null && SupportsChineseAndAscii(created))
                {
                    _ownedChineseFont = created;
                    return created;
                }
                if (created != null) Destroy(created);
            }
            catch
            {
                // Fall back to Unity default font if OS font enumeration is unavailable.
            }

            return null;
        }

        private static bool SupportsChineseAndAscii(Font font)
        {
            if (font == null) return false;
            try
            {
                if (font.dynamic)
                {
                    font.RequestCharactersInTexture(HudTextHelper.ChineseProbeText + "A0", 16, FontStyle.Normal);
                }

                if (!font.HasCharacter('A') || !font.HasCharacter('0')) return false;

                int supported = 0;
                foreach (char ch in HudTextHelper.ChineseProbeText)
                {
                    if (font.HasCharacter(ch)) supported++;
                }
                return supported >= Math.Max(1, HudTextHelper.ChineseProbeText.Length * 4 / 5);
            }
            catch
            {
                return false;
            }
        }

        private static bool CanRenderChar(Font? font, char ch)
        {
            if (font == null) return true;
            try
            {
                if (font.dynamic)
                {
                    font.RequestCharactersInTexture(ch.ToString(), 16, FontStyle.Normal);
                }
                return font.HasCharacter(ch);
            }
            catch
            {
                return true;
            }
        }

        private static Font? FindGameFont()
        {
            Font? fallback = null;
            foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (font == null) continue;
                string name = font.name.ToLowerInvariant();
                if (name.Contains("perpetua") || name.Contains("trajan")) return font;
                if (fallback == null && (name.Contains("serif") || name.Contains("display"))) fallback = font;
            }
            return fallback;
        }

        private static Texture2D CreateMedallion(int size)
        {
            Texture2D texture = new Texture2D(size, size);
            texture.name = "HallownestWayfinder Medallion";
            float center = (size - 1) * 0.5f;
            float radius = size * 0.47f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    Color color;
                    if (distance > radius) color = Color.clear;
                    else if (distance > radius - 3f) color = new Color(0.75f, 0.86f, 0.93f, 0.92f);
                    else if (distance > radius - 6f) color = new Color(0.22f, 0.35f, 0.48f, 0.92f);
                    else color = new Color(0.02f, 0.035f, 0.065f, 0.94f);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateArrow(int size)
        {
            Texture2D texture = new Texture2D(size, size);
            texture.name = "HallownestWayfinder Arrow";
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float normalizedY = y / (float)(size - 1);
                    float halfWidth = normalizedY < 0.55f
                        ? 6f
                        : (1f - normalizedY) / 0.45f * center * 0.72f;
                    bool shaft = normalizedY < 0.64f && Mathf.Abs(x - center) <= 5f;
                    bool head = normalizedY >= 0.55f && Mathf.Abs(x - center) <= halfWidth;
                    float edge = Mathf.Abs(x - center);
                    Color color = shaft || head
                        ? new Color(0.72f, 0.9f, 1f, edge > halfWidth - 2f ? 0.7f : 0.95f)
                        : Color.clear;
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (_background != null) Destroy(_background);
            if (_medallion != null) Destroy(_medallion);
            if (_arrow != null) Destroy(_arrow);
            if (_ownedChineseFont != null) Destroy(_ownedChineseFont);
            IconLoader.Unload();
        }
    }
}
