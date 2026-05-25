using System;
using System.Collections.Generic;
using GateCheck.Core;
using GateCheck.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateCheck.UI
{
    public sealed class ShiftController : MonoBehaviour
    {
        [SerializeField] private string resultsSceneName = "Results";
        [SerializeField] private bool enableAudioHooks = true;
        [SerializeField] private bool enableHaptics = true;

        private readonly Dictionary<ToolType, Button> toolButtons = new Dictionary<ToolType, Button>();
        private readonly Dictionary<Decision, Button> decisionButtons = new Dictionary<Decision, Button>();
        private readonly Dictionary<CheckKey, Button> checkButtons = new Dictionary<CheckKey, Button>();

        private ShiftRunState run;
        private bool resultsRequested;
        private RectTransform uiRoot;
        private RectTransform contentRoot;
        private RectTransform travelerCard;
        private RectTransform documentStack;
        private RectTransform scannerLine;
        private ScrollRect contentScroll;
        private CanvasGroup travelerGroup;
        private CanvasGroup documentGroup;
        private CanvasGroup stampGroup;
        private CanvasGroup scorePopGroup;
        private CanvasGroup alertPulseGroup;
        private CanvasGroup quarantineGroup;
        private TMP_Text timeValue;
        private TMP_Text caseValue;
        private TMP_Text scoreValue;
        private TMP_Text streakValue;
        private TMP_Text stampText;
        private TMP_Text scorePopText;
        private Button nBackMatchButton;
        private Button nBackNewButton;
        private int renderedCaseIndex = -1;
        private int renderedDocumentCards;
        private float caseIntroTimer;
        private float scannerTimer;
        private float stampTimer;
        private float scorePopTimer;
        private float shakeTimer;
        private float alertTimer;

        public ShiftRunState ActiveRun
        {
            get { return run; }
        }

        public PassengerCase CurrentCase
        {
            get { return run == null ? null : run.CurrentCase; }
        }

        public int UsedToolCount
        {
            get { return run == null ? 0 : run.UsedTools.Count; }
        }

        public string LastFeedbackMessage
        {
            get { return run == null || run.LastCheckFeedback == null ? string.Empty : run.LastCheckFeedback.Message; }
        }

        public bool IsMobileUiBuiltForTests
        {
            get { return uiRoot != null && GameObject.Find("BottomActionDock") != null && GameObject.Find("DocumentStack") != null; }
        }

        public int DocumentCardCountForTests
        {
            get { return renderedDocumentCards; }
        }

        private void OnEnable()
        {
            UnityGameLog.Initialize();
            Screen.orientation = ScreenOrientation.Portrait;
            BeginShift(GateCheckSession.EnsureShift());
            BuildUi();
            RefreshCaseView(true);
            StartCaseIntro();
        }

        private void Update()
        {
            if (run == null || resultsRequested)
            {
                return;
            }

            run.Tick(Time.deltaTime);
            RefreshTopBar();
            AnimateUi();

            if (run.IsFinished)
            {
                SaveProgressAndOpenResults();
                return;
            }

            if (run.CurrentIndex != renderedCaseIndex)
            {
                RefreshCaseView(true);
                StartCaseIntro();
            }
        }

        public void UseToolForTests(ToolType tool)
        {
            UseTool(tool);
        }

        public void SubmitDecisionForTests(Decision decision)
        {
            SubmitDecision(decision);
        }

        public void ForceEndShiftForTests()
        {
            if (run == null)
            {
                BeginShift(GateCheckSession.EnsureShift());
            }

            run.FinishShift("test_forced");
            SaveProgressAndOpenResults();
        }

        private void BeginShift(Shift shift)
        {
            resultsRequested = false;
            run = new ShiftRunState(shift, UnityGameLog.Log, Debug.isDebugBuild);
        }

        private void BuildUi()
        {
            if (uiRoot != null)
            {
                Destroy(uiRoot.gameObject);
            }

            toolButtons.Clear();
            decisionButtons.Clear();
            checkButtons.Clear();

            MobileLayoutMetrics metrics = CalculateLayoutMetrics();

            uiRoot = GateCheckUiFactory.CreateCanvas("ShiftCanvas", transform);

            RectTransform safeFrame = GateCheckUiFactory.CreateVerticalGroup(
                uiRoot,
                "ShiftSafeFrame",
                8f,
                new RectOffset(metrics.Margin, metrics.Margin, metrics.Margin, metrics.Margin),
                GateCheckTheme.Background);
            GateCheckUiFactory.Stretch(safeFrame);
            safeFrame.gameObject.AddComponent<MobileSafeAreaFitter>();

            RectTransform topBar = GateCheckUiFactory.CreateHorizontalGroup(
                safeFrame,
                "TopStatusBar",
                6f,
                new RectOffset(6, 6, 6, 6),
                GateCheckTheme.ConsoleRaised);
            GateCheckUiFactory.Layout(topBar.gameObject, metrics.TopBarHeight, metrics.TopBarHeight);
            timeValue = CreateStatusPill(topBar, "TIME");
            caseValue = CreateStatusPill(topBar, "CASE");
            scoreValue = CreateStatusPill(topBar, "SCORE");
            streakValue = CreateStatusPill(topBar, "STREAK");

            contentScroll = GateCheckUiFactory.CreateScrollView(safeFrame, "ShiftContentScroll", false, true);
            GateCheckUiFactory.Layout(contentScroll.gameObject, metrics.ContentHeight, -1f, 1f);
            contentRoot = contentScroll.content;

            RectTransform dock = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "BottomActionDock",
                8f,
                new RectOffset(8, 8, 8, 8),
                GateCheckTheme.ConsoleRaised);
            GateCheckUiFactory.Layout(dock.gameObject, metrics.DockHeight, metrics.DockHeight);
            BuildDock(dock);
            BuildOverlays();
        }

        private TMP_Text CreateStatusPill(Transform parent, string label)
        {
            RectTransform pill = GateCheckUiFactory.CreateVerticalGroup(
                parent,
                label + "Pill",
                0f,
                new RectOffset(5, 5, 3, 3),
                GateCheckTheme.Console);
            GateCheckUiFactory.Layout(pill.gameObject, 46f, 46f);

            TMP_Text labelText = GateCheckUiFactory.CreateText(pill, "Label", label, 9f, GateCheckTheme.MutedText, FontStyles.Bold, TextAlignmentOptions.Center);
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 7f;
            labelText.fontSizeMax = 9f;

            TMP_Text value = GateCheckUiFactory.CreateText(pill, "Value", "--", 18f, GateCheckTheme.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            value.enableAutoSizing = true;
            value.fontSizeMin = 10f;
            value.fontSizeMax = 18f;
            return value;
        }

        private void BuildDock(Transform dock)
        {
            RectTransform tools = GateCheckUiFactory.CreateHorizontalGroup(dock, "ToolButtonRow", 6f, new RectOffset(0, 0, 0, 0));
            GateCheckUiFactory.Layout(tools.gameObject, 50f, 50f);
            AddToolButton(tools, ToolType.Scanner, "SCAN");
            AddToolButton(tools, ToolType.Interview, "TALK");
            AddToolButton(tools, ToolType.Watchlist, "LIST");
            AddToolButton(tools, ToolType.Search, "BAG");

            RectTransform decisions = GateCheckUiFactory.CreateHorizontalGroup(dock, "DecisionButtonRow", 8f, new RectOffset(0, 0, 0, 0));
            GateCheckUiFactory.Layout(decisions.gameObject, 64f, 64f);
            AddDecisionButton(decisions, Decision.Approve, "APPROVE");
            AddDecisionButton(decisions, Decision.Deny, "DENY");
            AddDecisionButton(decisions, Decision.Detain, "DETAIN");
        }

        private void AddToolButton(Transform parent, ToolType tool, string label)
        {
            Button button = GateCheckUiFactory.CreateButton(parent, tool + "Button", label, GateCheckTheme.Blue, Color.white, 15f);
            button.onClick.AddListener(() => UseTool(tool));
            GateCheckUiFactory.Layout(button.gameObject, MobileLayoutProfile.RequiredTouchHeight, 50f);
            toolButtons[tool] = button;
        }

        private void AddDecisionButton(Transform parent, Decision decision, string label)
        {
            Button button = GateCheckUiFactory.CreateButton(parent, decision + "Button", label, GateCheckTheme.DecisionColor(decision), GateCheckTheme.PaperInk, 16f);
            button.onClick.AddListener(() => SubmitDecision(decision));
            GateCheckUiFactory.Layout(button.gameObject, 60f, 64f);
            decisionButtons[decision] = button;
        }

        private void BuildOverlays()
        {
            RectTransform quarantine = GateCheckUiFactory.CreatePanel(uiRoot, "QuarantineGlitchOverlay", GateCheckTheme.WarningGreen);
            GateCheckUiFactory.Stretch(quarantine);
            quarantineGroup = quarantine.gameObject.AddComponent<CanvasGroup>();
            quarantineGroup.alpha = 0f;
            quarantineGroup.blocksRaycasts = false;

            RectTransform alert = GateCheckUiFactory.CreatePanel(uiRoot, "AlertPulseOverlay", GateCheckTheme.Red);
            GateCheckUiFactory.Stretch(alert);
            alertPulseGroup = alert.gameObject.AddComponent<CanvasGroup>();
            alertPulseGroup.alpha = 0f;
            alertPulseGroup.blocksRaycasts = false;

            RectTransform stamp = GateCheckUiFactory.CreatePanel(uiRoot, "StampFeedback", new Color(0f, 0f, 0f, 0f));
            stamp.anchorMin = new Vector2(0.5f, 0.5f);
            stamp.anchorMax = new Vector2(0.5f, 0.5f);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(270f, 86f);
            stamp.anchoredPosition = new Vector2(0f, 42f);
            stampText = GateCheckUiFactory.CreateText(stamp, "StampText", string.Empty, 34f, GateCheckTheme.Mint, FontStyles.Bold, TextAlignmentOptions.Center);
            stampText.enableAutoSizing = true;
            stampText.fontSizeMin = 20f;
            stampText.fontSizeMax = 34f;
            GateCheckUiFactory.Stretch(stampText.rectTransform);
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            stampGroup.alpha = 0f;
            stampGroup.blocksRaycasts = false;

            RectTransform scorePop = GateCheckUiFactory.CreatePanel(uiRoot, "ScorePop", new Color(0f, 0f, 0f, 0f));
            scorePop.anchorMin = new Vector2(0.5f, 1f);
            scorePop.anchorMax = new Vector2(0.5f, 1f);
            scorePop.pivot = new Vector2(0.5f, 1f);
            scorePop.sizeDelta = new Vector2(160f, 42f);
            scorePop.anchoredPosition = new Vector2(0f, -86f);
            scorePopText = GateCheckUiFactory.CreateText(scorePop, "ScorePopText", string.Empty, 24f, GateCheckTheme.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            GateCheckUiFactory.Stretch(scorePopText.rectTransform);
            scorePopGroup = scorePop.gameObject.AddComponent<CanvasGroup>();
            scorePopGroup.alpha = 0f;
            scorePopGroup.blocksRaycasts = false;
        }

        private void RefreshCaseView(bool resetScroll)
        {
            if (run == null || run.CurrentCase == null || contentRoot == null)
            {
                return;
            }

            renderedCaseIndex = run.CurrentIndex;
            checkButtons.Clear();
            GateCheckUiFactory.ClearChildren(contentRoot);

            DrawTraveler();
            DrawRules();
            DrawMemoryPanel();
            DrawDocuments();
            DrawChecks();
            DrawFeedback();
            RefreshTopBar();
            RefreshToolButtons();
            RefreshNBackButtons();
            RefreshCheckButtons();

            if (resetScroll && contentScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                contentScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void DrawTraveler()
        {
            PassengerCase passengerCase = run.CurrentCase;
            PassengerProfile passenger = passengerCase.Passenger;
            Color accent = GateCheckTheme.ScenarioColor(passengerCase.Scenario);

            travelerCard = GateCheckUiFactory.CreateHorizontalGroup(
                contentRoot,
                "TravelerHeader",
                10f,
                new RectOffset(10, 10, 10, 10),
                GateCheckTheme.ConsoleRaised);
            GateCheckUiFactory.Layout(travelerCard.gameObject, 104f, 118f);
            travelerGroup = travelerCard.gameObject.AddComponent<CanvasGroup>();

            RectTransform avatar = GateCheckUiFactory.CreateVerticalGroup(
                travelerCard,
                "TravelerAvatar",
                2f,
                new RectOffset(4, 4, 4, 4),
                accent);
            GateCheckUiFactory.Layout(avatar.gameObject, 74f, 74f, -1f, 72f, 72f);

            TMP_Text face = GateCheckUiFactory.CreateText(avatar, "FaceCode", passenger.FaceCode, 13f, GateCheckTheme.PaperInk, FontStyles.Bold, TextAlignmentOptions.Center);
            face.enableAutoSizing = true;
            face.fontSizeMin = 8f;
            face.fontSizeMax = 13f;

            RectTransform info = GateCheckUiFactory.CreateVerticalGroup(travelerCard, "TravelerInfo", 2f, new RectOffset(0, 0, 0, 0));
            TMP_Text name = GateCheckUiFactory.CreateText(info, "Name", passenger.Name, 22f, GateCheckTheme.Text, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 22f;
            name.overflowMode = TextOverflowModes.Ellipsis;

            TMP_Text details = GateCheckUiFactory.CreateText(info, "Details", passenger.Nationality + " / age " + passenger.Age + " / " + passengerCase.Scenario, 13f, GateCheckTheme.MutedText, FontStyles.Bold);
            details.textWrappingMode = TextWrappingModes.NoWrap;
            details.enableAutoSizing = true;
            details.fontSizeMin = 10f;
            details.fontSizeMax = 13f;
            details.overflowMode = TextOverflowModes.Ellipsis;

            TMP_Text phrase = GateCheckUiFactory.CreateText(info, "Phrase", "\"" + passenger.Phrase + "\"", 14f, GateCheckTheme.Text);
            phrase.enableAutoSizing = true;
            phrase.fontSizeMin = 10f;
            phrase.fontSizeMax = 14f;

            TMP_Text flavor = GateCheckUiFactory.CreateText(info, "Flavor", passengerCase.Flavor, 12f, GateCheckTheme.MutedText);
            flavor.enableAutoSizing = true;
            flavor.fontSizeMin = 9f;
            flavor.fontSizeMax = 12f;
        }

        private void DrawRules()
        {
            PassengerCase passengerCase = run.CurrentCase;
            RectTransform card = CreateConsoleCard("RuleStrip", "Active Desk Rules", GateCheckTheme.Amber);

            if (!string.IsNullOrWhiteSpace(passengerCase.EventTitle))
            {
                TMP_Text eventText = GateCheckUiFactory.CreateText(card, "EventBanner", passengerCase.EventTitle, 15f, GateCheckTheme.Amber, FontStyles.Bold);
                eventText.overflowMode = TextOverflowModes.Overflow;
            }

            List<ShiftRule> activeRules = RuleService.GetActiveRules(run.Shift.Rules, passengerCase.Index);
            int start = Math.Max(0, activeRules.Count - 3);
            for (int i = start; i < activeRules.Count; i++)
            {
                ShiftRule rule = activeRules[i];
                TMP_Text ruleText = GateCheckUiFactory.CreateText(card, "Rule" + i, rule.Label + ": " + rule.Detail, 13f, GateCheckTheme.Text);
                ruleText.overflowMode = TextOverflowModes.Overflow;
            }
        }

        private void DrawMemoryPanel()
        {
            RectTransform card = CreateConsoleCard("MemoryPanel", "Memory", GateCheckTheme.Violet);

            if (run.CurrentPrompt == null)
            {
                GateCheckUiFactory.CreateText(card, "MemoryIdle", "No prompt yet. Keep the last traveler in mind.", 13f, GateCheckTheme.MutedText);
                return;
            }

            NBackPrompt prompt = run.CurrentPrompt;
            GateCheckUiFactory.CreateText(card, "MemoryPrompt", "Match the " + prompt.Label + " from " + prompt.Level + " traveler(s) back?", 15f, GateCheckTheme.Text, FontStyles.Bold);
            GateCheckUiFactory.CreateText(card, "MemoryCurrent", "Now: " + prompt.CurrentValue, 12f, GateCheckTheme.MutedText);

            RectTransform row = GateCheckUiFactory.CreateHorizontalGroup(card, "MemoryAnswerRow", 8f, new RectOffset(0, 0, 2, 0));
            GateCheckUiFactory.Layout(row.gameObject, 50f, 50f);
            nBackMatchButton = GateCheckUiFactory.CreateButton(row, "MemoryMatchButton", "MATCH", GateCheckTheme.Violet, Color.white, 15f);
            nBackMatchButton.onClick.AddListener(() => SetNBackAnswer(true));
            nBackNewButton = GateCheckUiFactory.CreateButton(row, "MemoryNewButton", "NEW", GateCheckTheme.Console, GateCheckTheme.Text, 15f);
            nBackNewButton.onClick.AddListener(() => SetNBackAnswer(false));
        }

        private void DrawDocuments()
        {
            PassengerCase passengerCase = run.CurrentCase;
            Documents docs = passengerCase.Documents;
            Luggage luggage = passengerCase.Luggage;
            renderedDocumentCards = 0;

            documentStack = GateCheckUiFactory.CreateVerticalGroup(
                contentRoot,
                "DocumentStack",
                8f,
                new RectOffset(0, 0, 0, 0));
            documentGroup = documentStack.gameObject.AddComponent<CanvasGroup>();

            scannerLine = GateCheckUiFactory.CreatePanel(documentStack, "ScannerSweepLine", new Color(GateCheckTheme.Blue.r, GateCheckTheme.Blue.g, GateCheckTheme.Blue.b, 0.72f));
            LayoutElement ignore = scannerLine.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;
            scannerLine.anchorMin = new Vector2(0f, 0f);
            scannerLine.anchorMax = new Vector2(0f, 1f);
            scannerLine.pivot = new Vector2(0.5f, 0.5f);
            scannerLine.sizeDelta = new Vector2(5f, 0f);
            scannerLine.gameObject.SetActive(false);

            AddPaperCard("Passport", "ID",
                Row("Name", docs.PassportName),
                Row("Number", docs.PassportNumber),
                Row("Nation", passengerCase.Passenger.Nationality),
                Row("Icon", docs.PassportIcon),
                Row("Expiry", docs.Expiry));

            AddPaperCard(passengerCase.Scenario == ScenarioType.Train ? "Ticket" : "Boarding Pass", passengerCase.Scenario == ScenarioType.Train ? "RAIL" : "BP",
                Row("Name", docs.BoardingName),
                Row("Flight", docs.BoardingFlight),
                Row("Destination", docs.BoardingDestination),
                Row("Gate", docs.BoardingGate),
                Row("Seat", docs.Seat));

            if (passengerCase.Passenger.Nationality == "Orba" || !string.IsNullOrWhiteSpace(docs.VisaName))
            {
                AddPaperCard("Visa", "VIS",
                    Row("Name", docs.VisaName),
                    Row("Country", docs.VisaCountry));
            }

            AddPaperCard("Luggage", "BAG",
                Row("Color", luggage.Color),
                Row("Tag", luggage.TagDestination),
                Row("Declared", luggage.DeclaredItem),
                Row("Scan", run.HasUsedTool(ToolType.Scanner) ? luggage.ScannedItem : "scanner required"));

            if (passengerCase.Scenario == ScenarioType.Train)
            {
                AddPaperCard("Train Stamp", "TRN",
                    Row("Route", docs.Route),
                    Row("Stamp", docs.TrainStamp),
                    Row("Expected zone", ShiftGenerator.GetExpectedSeatZoneFromStamp(docs.TrainStamp)),
                    Row("Seat zone", ShiftGenerator.GetSeatZone(docs.Seat)));
            }

            if (passengerCase.Scenario == ScenarioType.Cruise)
            {
                AddPaperCard("Cruise Papers", "SHIP",
                    Row("Manifest", docs.ManifestName),
                    Row("Cabin", docs.Cabin),
                    Row("Crew badge", docs.CrewBadge));
            }

            if (passengerCase.Scenario == ScenarioType.Quarantine)
            {
                AddPaperCard("Health Card", "HLTH",
                    Row("Stamp", docs.HealthStamp),
                    Row("Interview", run.HasUsedTool(ToolType.Interview) ? "notes recorded" : "not interviewed"));
            }
        }

        private void DrawChecks()
        {
            RectTransform card = CreateConsoleCard("CheckChipsPanel", "Checks", GateCheckTheme.Blue);
            ScrollRect chips = GateCheckUiFactory.CreateScrollView(card, "CheckChipsScroll", true, false);
            GateCheckUiFactory.Layout(chips.gameObject, 50f, 50f);

            Array values = Enum.GetValues(typeof(CheckKey));
            for (int i = 0; i < values.Length; i++)
            {
                CheckKey check = (CheckKey)values.GetValue(i);
                Button button = GateCheckUiFactory.CreateButton(chips.content, check + "CheckButton", check.ToString().ToUpperInvariant(), GateCheckTheme.Console, GateCheckTheme.Text, 13f);
                GateCheckUiFactory.Layout(button.gameObject, 48f, 48f, -1f, 82f, 94f);
                CheckKey captured = check;
                button.onClick.AddListener(() => SelectCheck(captured));
                checkButtons[check] = button;
            }
        }

        private void DrawFeedback()
        {
            RectTransform card = CreateConsoleCard("DeskNotesCard", "Desk Notes", GateCheckTheme.Mint);
            string message = "Tap a check or use a tool. Stamp when the papers make sense.";
            Color color = GateCheckTheme.MutedText;

            if (run.LastCheckFeedback != null && run.LastCheck.HasValue)
            {
                message = run.LastCheck.Value + ": " + run.LastCheckFeedback.Status + " - " + run.LastCheckFeedback.Message;
                color = GateCheckTheme.FeedbackColor(run.LastCheckFeedback.Status);
            }

            if (!string.IsNullOrWhiteSpace(run.LastDecisionSummary))
            {
                message = string.IsNullOrWhiteSpace(message) ? run.LastDecisionSummary : message + "\n" + run.LastDecisionSummary;
            }

            TMP_Text notes = GateCheckUiFactory.CreateText(card, "DeskNotesText", message, 14f, color);
            notes.overflowMode = TextOverflowModes.Overflow;
        }

        private RectTransform CreateConsoleCard(string name, string title, Color accent)
        {
            RectTransform card = GateCheckUiFactory.CreateVerticalGroup(
                contentRoot,
                name,
                6f,
                new RectOffset(10, 10, 9, 9),
                GateCheckTheme.ConsoleRaised);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.38f);
            outline.effectDistance = new Vector2(2f, -2f);
            TMP_Text heading = GateCheckUiFactory.CreateText(card, "Heading", title, 13f, accent, FontStyles.Bold);
            heading.characterSpacing = 2f;
            heading.overflowMode = TextOverflowModes.Overflow;
            return card;
        }

        private void AddPaperCard(string title, string icon, params string[] rows)
        {
            RectTransform card = GateCheckUiFactory.CreateVerticalGroup(
                documentStack,
                title.Replace(" ", string.Empty) + "Card",
                5f,
                new RectOffset(10, 10, 9, 9),
                GateCheckTheme.Paper);
            renderedDocumentCards++;
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.286f, 0.220f, 0.135f, 0.32f);
            outline.effectDistance = new Vector2(1f, -1f);

            RectTransform header = GateCheckUiFactory.CreateHorizontalGroup(card, "Header", 8f, new RectOffset(0, 0, 0, 1));
            GateCheckUiFactory.Layout(header.gameObject, 34f, 34f);

            RectTransform iconBox = GateCheckUiFactory.CreatePanel(header, "Icon", GateCheckTheme.ScenarioColor(run.CurrentCase.Scenario));
            GateCheckUiFactory.Layout(iconBox.gameObject, 32f, 32f, -1f, 42f, 46f);
            TMP_Text iconText = GateCheckUiFactory.CreateText(iconBox, "IconText", icon, 11f, GateCheckTheme.PaperInk, FontStyles.Bold, TextAlignmentOptions.Center);
            iconText.enableAutoSizing = true;
            iconText.fontSizeMin = 7f;
            iconText.fontSizeMax = 11f;
            GateCheckUiFactory.Stretch(iconText.rectTransform);

            TMP_Text heading = GateCheckUiFactory.CreateText(header, "Title", title.ToUpperInvariant(), 16f, GateCheckTheme.PaperInk, FontStyles.Bold);
            heading.overflowMode = TextOverflowModes.Overflow;

            for (int i = 0; i < rows.Length; i++)
            {
                string[] parts = rows[i].Split(new[] { ':' }, 2);
                string label = parts.Length > 0 ? parts[0] : string.Empty;
                string value = parts.Length > 1 ? parts[1].TrimStart() : rows[i];
                AddPaperRow(card, label, value, i);
            }
        }

        private void AddPaperRow(Transform card, string label, string value, int index)
        {
            RectTransform row = GateCheckUiFactory.CreateHorizontalGroup(card, "Row" + index, 6f, new RectOffset(0, 0, 0, 0));
            GateCheckUiFactory.Layout(row.gameObject, 30f, 30f);

            TMP_Text labelText = GateCheckUiFactory.CreateText(row, "Label", label.ToUpperInvariant(), 11f, GateCheckTheme.PaperMuted, FontStyles.Bold);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 8f;
            labelText.fontSizeMax = 11f;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            GateCheckUiFactory.Layout(labelText.gameObject, -1f, -1f, -1f, 82f, 88f);

            TMP_Text valueText = GateCheckUiFactory.CreateText(row, "Value", Safe(value), 14f, GateCheckTheme.PaperInk, FontStyles.Bold);
            valueText.textWrappingMode = TextWrappingModes.NoWrap;
            valueText.enableAutoSizing = true;
            valueText.fontSizeMin = 9f;
            valueText.fontSizeMax = 14f;
            valueText.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void UseTool(ToolType tool)
        {
            if (run == null)
            {
                return;
            }

            bool wasUsed = run.HasUsedTool(tool);
            run.UseTool(tool);
            if (!wasUsed)
            {
                PlayAudioHook("tool_" + tool);
                if (tool == ToolType.Scanner)
                {
                    scannerTimer = 0.42f;
                }
            }

            if (run.IsFinished)
            {
                SaveProgressAndOpenResults();
                return;
            }

            RefreshCaseView(false);
        }

        private void SelectCheck(CheckKey check)
        {
            if (run == null)
            {
                return;
            }

            run.SelectCheck(check);
            RefreshCaseView(false);
        }

        private void SetNBackAnswer(bool answer)
        {
            if (run == null)
            {
                return;
            }

            run.SetNBackAnswer(answer);
            RefreshNBackButtons();
            PlayAudioHook("memory_toggle");
        }

        private void SubmitDecision(Decision decision)
        {
            if (run == null || run.CurrentCase == null)
            {
                return;
            }

            PassengerCase passengerCase = run.CurrentCase;
            int scoreBefore = run.Score;
            bool correct = decision == passengerCase.ExpectedDecision;
            bool missedDetain = passengerCase.ExpectedDecision == Decision.Detain && !correct;

            run.SubmitDecision(decision);
            TriggerDecisionFeedback(decision, correct, run.Score - scoreBefore, missedDetain);

            if (run.IsFinished)
            {
                SaveProgressAndOpenResults();
                return;
            }

            RefreshCaseView(true);
            StartCaseIntro();
        }

        private void TriggerDecisionFeedback(Decision decision, bool correct, int scoreDelta, bool missedDetain)
        {
            string label = decision.ToString().ToUpperInvariant();
            stampText.text = label;
            stampText.color = GateCheckTheme.DecisionColor(decision);
            stampTimer = 0.58f;

            scorePopText.text = scoreDelta >= 0 ? "+" + scoreDelta : scoreDelta.ToString();
            scorePopText.color = scoreDelta >= 0 ? GateCheckTheme.Mint : GateCheckTheme.Red;
            scorePopTimer = 0.7f;

            if (!correct)
            {
                shakeTimer = 0.38f;
                alertTimer = missedDetain ? 0.55f : 0.35f;
                PulseHaptics(true);
                PlayAudioHook(missedDetain ? "missed_detain" : "citation");
            }
            else
            {
                PulseHaptics(decision != Decision.Approve);
                PlayAudioHook("stamp_" + decision);
            }

            if (decision == Decision.Detain)
            {
                alertTimer = Mathf.Max(alertTimer, 0.35f);
            }
        }

        private void RefreshTopBar()
        {
            if (run == null || timeValue == null)
            {
                return;
            }

            timeValue.text = FormatTime(run.RemainingSeconds);
            caseValue.text = (Math.Min(run.CurrentIndex + 1, run.Shift.Queue.Count)) + "/" + run.Shift.Queue.Count;
            scoreValue.text = run.Score.ToString();
            streakValue.text = run.Streak.ToString();
        }

        private void RefreshToolButtons()
        {
            foreach (KeyValuePair<ToolType, Button> entry in toolButtons)
            {
                Color color = run != null && run.HasUsedTool(entry.Key)
                    ? new Color(GateCheckTheme.Blue.r * 0.72f, GateCheckTheme.Blue.g * 0.86f, GateCheckTheme.Blue.b, 1f)
                    : GateCheckTheme.Blue;
                GateCheckUiFactory.SetButtonColor(entry.Value, color);
            }
        }

        private void RefreshNBackButtons()
        {
            if (run == null || run.CurrentPrompt == null || nBackMatchButton == null || nBackNewButton == null)
            {
                return;
            }

            GateCheckUiFactory.SetButtonColor(nBackMatchButton, run.SelectedNBackAnswer == true ? GateCheckTheme.Violet : GateCheckTheme.Console);
            GateCheckUiFactory.SetButtonColor(nBackNewButton, run.SelectedNBackAnswer == false ? GateCheckTheme.Violet : GateCheckTheme.Console);
        }

        private void RefreshCheckButtons()
        {
            foreach (KeyValuePair<CheckKey, Button> entry in checkButtons)
            {
                bool selected = run != null && run.LastCheck.HasValue && run.LastCheck.Value == entry.Key;
                GateCheckUiFactory.SetButtonColor(entry.Value, selected ? GateCheckTheme.Blue : GateCheckTheme.Console);
            }
        }

        private void StartCaseIntro()
        {
            caseIntroTimer = 0f;
            if (travelerGroup != null)
            {
                travelerGroup.alpha = 0f;
            }

            if (documentGroup != null)
            {
                documentGroup.alpha = 0f;
            }
        }

        private void AnimateUi()
        {
            float delta = Time.deltaTime;
            caseIntroTimer += delta;
            float intro = EaseOut(Mathf.Clamp01(caseIntroTimer / 0.24f));

            if (travelerGroup != null)
            {
                travelerGroup.alpha = intro;
            }

            if (travelerCard != null)
            {
                travelerCard.anchoredPosition = new Vector2(Mathf.Lerp(18f, 0f, intro), travelerCard.anchoredPosition.y);
            }

            if (documentGroup != null)
            {
                documentGroup.alpha = intro;
            }

            if (documentStack != null)
            {
                float shakeOffset = 0f;
                if (shakeTimer > 0f)
                {
                    shakeTimer -= delta;
                    shakeOffset = Mathf.Sin((0.38f - shakeTimer) * 70f) * 8f * Mathf.Clamp01(shakeTimer / 0.38f);
                }

                documentStack.anchoredPosition = new Vector2(shakeOffset, Mathf.Lerp(14f, 0f, intro));
                documentStack.localScale = Vector3.one * Mathf.Lerp(0.985f, 1f, intro);
            }

            AnimateScanner(delta);
            AnimateStamp(delta);
            AnimateScorePop(delta);
            AnimateAlert(delta);
            AnimateQuarantine();
        }

        private void AnimateScanner(float delta)
        {
            if (scannerLine == null)
            {
                return;
            }

            if (scannerTimer <= 0f)
            {
                scannerLine.gameObject.SetActive(false);
                return;
            }

            scannerTimer -= delta;
            scannerLine.gameObject.SetActive(true);
            float t = 1f - Mathf.Clamp01(scannerTimer / 0.42f);
            float width = documentStack == null ? 320f : Mathf.Max(300f, documentStack.rect.width);
            scannerLine.anchoredPosition = new Vector2(Mathf.Lerp(0f, width, t), 0f);
        }

        private void AnimateStamp(float delta)
        {
            if (stampGroup == null)
            {
                return;
            }

            if (stampTimer <= 0f)
            {
                stampGroup.alpha = 0f;
                return;
            }

            stampTimer -= delta;
            float t = Mathf.Clamp01(stampTimer / 0.58f);
            stampGroup.alpha = Mathf.Sin((1f - t) * Mathf.PI);
            stampGroup.transform.localScale = Vector3.one * Mathf.Lerp(1.18f, 0.96f, 1f - t);
        }

        private void AnimateScorePop(float delta)
        {
            if (scorePopGroup == null)
            {
                return;
            }

            if (scorePopTimer <= 0f)
            {
                scorePopGroup.alpha = 0f;
                return;
            }

            scorePopTimer -= delta;
            float progress = 1f - Mathf.Clamp01(scorePopTimer / 0.7f);
            scorePopGroup.alpha = 1f - progress;
            ((RectTransform)scorePopGroup.transform).anchoredPosition = new Vector2(0f, Mathf.Lerp(-86f, -118f, progress));
        }

        private void AnimateAlert(float delta)
        {
            if (alertPulseGroup == null)
            {
                return;
            }

            if (alertTimer <= 0f)
            {
                alertPulseGroup.alpha = 0f;
                return;
            }

            alertTimer -= delta;
            alertPulseGroup.alpha = 0.18f * Mathf.Clamp01(alertTimer / 0.55f);
        }

        private void AnimateQuarantine()
        {
            if (quarantineGroup == null || run == null || run.CurrentCase == null)
            {
                return;
            }

            if (run.CurrentCase.Scenario != ScenarioType.Quarantine)
            {
                quarantineGroup.alpha = 0f;
                return;
            }

            quarantineGroup.alpha = 0.035f + Mathf.PingPong(Time.time * 0.04f, 0.035f);
        }

        private void SaveProgressAndOpenResults()
        {
            if (resultsRequested || run == null)
            {
                return;
            }

            resultsRequested = true;
            RunResult result = run.LastRunResult ?? run.FinishShift("manual");
            GateCheckSession.StoreRunResult(result);

            try
            {
                var store = new ProgressStore(Application.persistentDataPath, UnityGameLog.Log);
                GameProgress progress = store.SaveRunResult(result);
                GateCheckSession.StoreProgress(progress, "Progress saved.", true);
            }
            catch (Exception ex)
            {
                GateCheckSession.StoreProgress(null, "Progress save failed: " + ex.GetType().Name, false);
                UnityGameLog.Log("progress_save_exception", new Dictionary<string, object>
                {
                    { "type", ex.GetType().Name },
                    { "message", ex.Message }
                });
            }

            UnityGameLog.Log("scene_load_requested", new Dictionary<string, object>
            {
                { "from", "Shift" },
                { "to", resultsSceneName }
            });
            SceneManager.LoadScene(resultsSceneName);
        }

        private void PlayAudioHook(string hookId)
        {
            if (!enableAudioHooks)
            {
                return;
            }

            UnityGameLog.Log("audio_hook", new Dictionary<string, object>
            {
                { "id", hookId }
            });
        }

        private void PulseHaptics(bool strong)
        {
            if (!enableHaptics)
            {
                return;
            }

#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            UnityGameLog.Log("haptic_hook", new Dictionary<string, object>
            {
                { "strength", strong ? "warning" : "light" }
            });
        }

        private static string Row(string label, string value)
        {
            return label + ": " + Safe(value);
        }

        private static string Safe(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "missing" : value;
        }

        private static string FormatTime(double seconds)
        {
            int whole = Math.Max(0, (int)Math.Ceiling(seconds));
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }

        private static float EaseOut(float value)
        {
            return 1f - (1f - value) * (1f - value);
        }

        private static MobileLayoutMetrics CalculateLayoutMetrics()
        {
            Rect safeArea = Screen.safeArea;
            int safeTop = Screen.height <= 0 ? 0 : Mathf.Max(0, Mathf.RoundToInt(Screen.height - safeArea.yMax));
            int safeBottom = Mathf.Max(0, Mathf.RoundToInt(safeArea.yMin));
            return MobileLayoutProfile.CalculateForScreenPixels(Screen.width, Screen.height, safeTop, safeBottom);
        }
    }
}
