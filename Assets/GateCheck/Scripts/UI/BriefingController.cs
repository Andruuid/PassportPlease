using System.Collections.Generic;
using GateCheck.Core;
using GateCheck.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateCheck.UI
{
    public sealed class BriefingController : MonoBehaviour
    {
        [SerializeField] private int seed = GateCheckConstants.DefaultSeed;
        [SerializeField] private int durationSeconds = GateCheckConstants.DefaultShiftSeconds;
        [SerializeField] private string shiftSceneName = "Shift";

        private Shift shift;
        private RectTransform uiRoot;
        private RectTransform contentRoot;

        public Shift CurrentShift
        {
            get { return shift; }
        }

        private void OnEnable()
        {
            UnityGameLog.Initialize();
            Screen.orientation = ScreenOrientation.Portrait;
            shift = GateCheckSession.PrepareShift(seed, durationSeconds);
            UnityGameLog.Log("briefing_opened", new Dictionary<string, object>
            {
                { "seed", shift.Seed },
                { "duration", shift.DurationSeconds },
                { "queueLength", shift.Queue.Count }
            });
            BuildUi();
        }

        public void StartShift()
        {
            shift = GateCheckSession.PrepareShift(seed, durationSeconds);
            UnityGameLog.Log("scene_load_requested", new Dictionary<string, object>
            {
                { "from", "Briefing" },
                { "to", shiftSceneName }
            });
            SceneManager.LoadScene(shiftSceneName);
        }

        private void BuildUi()
        {
            if (uiRoot != null)
            {
                Destroy(uiRoot.gameObject);
            }

            MobileLayoutMetrics metrics = CalculateLayoutMetrics();

            uiRoot = GateCheckUiFactory.CreateCanvas("BriefingCanvas", transform);
            RectTransform safeFrame = GateCheckUiFactory.CreateVerticalGroup(
                uiRoot,
                "BriefingSafeFrame",
                10f,
                new RectOffset(metrics.Margin, metrics.Margin, metrics.Margin, metrics.Margin),
                GateCheckTheme.Background);
            GateCheckUiFactory.Stretch(safeFrame);
            safeFrame.gameObject.AddComponent<MobileSafeAreaFitter>();

            RectTransform header = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "BriefingHeader",
                2f,
                new RectOffset(12, 12, 12, 12),
                GateCheckTheme.ConsoleRaised);
            GateCheckUiFactory.Layout(header.gameObject, 96f, 108f);
            GateCheckUiFactory.CreateText(header, "Title", "GateCheck", 34f, GateCheckTheme.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            GateCheckUiFactory.CreateText(header, "Subtitle", shift.StartedAtLabel + " / Terminal K", 14f, GateCheckTheme.MutedText, FontStyles.Bold, TextAlignmentOptions.Center);

            ScrollRect scroll = GateCheckUiFactory.CreateScrollView(safeFrame, "BriefingScroll", false, true);
            GateCheckUiFactory.Layout(scroll.gameObject, metrics.ContentHeight, -1f, 1f);
            contentRoot = scroll.content;

            DrawCard("Shift", GateCheckTheme.Blue,
                "Duration: " + FormatTime(shift.DurationSeconds),
                "Queue: " + shift.Queue.Count + " travelers",
                "Seed: " + shift.Seed);

            DrawRules();

            DrawCard("Risk Themes", GateCheckTheme.Amber,
                "Airport document mismatches",
                "Border train route stamps",
                "Cruise manifest checks",
                "Alert wave and quarantine drills");

            string logPath = UnityGameLog.CurrentLogPath ?? "not initialized";
            DrawCard("Debug Log", GateCheckTheme.Violet, logPath);

            RectTransform dock = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "BriefingActionDock",
                0f,
                new RectOffset(0, 0, 0, 0),
                new Color(0f, 0f, 0f, 0f));
            GateCheckUiFactory.Layout(dock.gameObject, 64f, 64f);
            Button startButton = GateCheckUiFactory.CreateButton(dock, "StartShiftButton", "START SHIFT", GateCheckTheme.Mint, GateCheckTheme.PaperInk, 18f);
            GateCheckUiFactory.Layout(startButton.gameObject, 60f, 64f);
            startButton.onClick.AddListener(StartShift);
        }

        private void DrawRules()
        {
            RectTransform card = CreateCard("Starting Rules", GateCheckTheme.Mint);

            for (int i = 0; i < shift.Rules.Count; i++)
            {
                ShiftRule rule = shift.Rules[i];
                string prefix = rule.StartsAtCase == 0 ? "Active" : "Case " + (rule.StartsAtCase + 1);
                TMP_Text text = GateCheckUiFactory.CreateText(card, "Rule" + i, prefix + " - " + rule.Label + ": " + rule.Detail, 13f, GateCheckTheme.Text);
                text.overflowMode = TextOverflowModes.Overflow;
            }
        }

        private void DrawCard(string title, Color accent, params string[] rows)
        {
            RectTransform card = CreateCard(title, accent);
            for (int i = 0; i < rows.Length; i++)
            {
                TMP_Text text = GateCheckUiFactory.CreateText(card, "Row" + i, rows[i], 14f, GateCheckTheme.Text);
                text.overflowMode = TextOverflowModes.Overflow;
            }
        }

        private RectTransform CreateCard(string title, Color accent)
        {
            RectTransform card = GateCheckUiFactory.CreateVerticalGroup(
                contentRoot,
                title.Replace(" ", string.Empty) + "Card",
                6f,
                new RectOffset(10, 10, 9, 9),
                GateCheckTheme.ConsoleRaised);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.38f);
            outline.effectDistance = new Vector2(2f, -2f);
            TMP_Text heading = GateCheckUiFactory.CreateText(card, "Heading", title, 15f, accent, FontStyles.Bold);
            heading.characterSpacing = 1.5f;
            return card;
        }

        private static string FormatTime(int seconds)
        {
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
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
