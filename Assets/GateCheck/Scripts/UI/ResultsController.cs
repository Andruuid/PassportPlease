using System.Collections.Generic;
using GateCheck.Core;
using GateCheck.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateCheck.UI
{
    public sealed class ResultsController : MonoBehaviour
    {
        [SerializeField] private string briefingSceneName = "Briefing";

        private RunResult result;
        private GameProgress progress;
        private RectTransform uiRoot;
        private RectTransform contentRoot;

        public string SummaryTextForTests
        {
            get
            {
                return result == null
                    ? "No completed shift."
                    : "Processed " + result.Processed + " / Score " + result.Score;
            }
        }

        private void OnEnable()
        {
            UnityGameLog.Initialize();
            Screen.orientation = ScreenOrientation.Portrait;
            result = GateCheckSession.LastRunResult;
            progress = GateCheckSession.LastProgress;

            if (progress == null)
            {
                var store = new ProgressStore(Application.persistentDataPath, UnityGameLog.Log);
                progress = store.LoadProgress();
                GateCheckSession.StoreProgress(progress, "Progress loaded.", false);
            }

            UnityGameLog.Log("results_opened", new Dictionary<string, object>
            {
                { "hasResult", result != null },
                { "bestScore", progress == null ? 0 : progress.BestScore }
            });
            BuildUi();
        }

        private void BuildUi()
        {
            if (uiRoot != null)
            {
                Destroy(uiRoot.gameObject);
            }

            MobileLayoutMetrics metrics = CalculateLayoutMetrics();

            uiRoot = GateCheckUiFactory.CreateCanvas("ResultsCanvas", transform);
            RectTransform safeFrame = GateCheckUiFactory.CreateVerticalGroup(
                uiRoot,
                "ResultsSafeFrame",
                10f,
                new RectOffset(metrics.Margin, metrics.Margin, metrics.Margin, metrics.Margin),
                GateCheckTheme.Background);
            GateCheckUiFactory.Stretch(safeFrame);
            safeFrame.gameObject.AddComponent<MobileSafeAreaFitter>();

            RectTransform header = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "ResultsHeader",
                2f,
                new RectOffset(12, 12, 12, 12),
                GateCheckTheme.ConsoleRaised);
            GateCheckUiFactory.Layout(header.gameObject, 90f, 104f);
            GateCheckUiFactory.CreateText(header, "Title", "Shift Results", 30f, GateCheckTheme.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            GateCheckUiFactory.CreateText(header, "Summary", SummaryTextForTests, 14f, GateCheckTheme.MutedText, FontStyles.Bold, TextAlignmentOptions.Center);

            ScrollRect scroll = GateCheckUiFactory.CreateScrollView(safeFrame, "ResultsScroll", false, true);
            GateCheckUiFactory.Layout(scroll.gameObject, metrics.ContentHeight, -1f, 1f);
            contentRoot = scroll.content;

            DrawRunSummary();
            DrawProgressSummary();

            RectTransform dock = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "ResultsActionDock",
                0f,
                new RectOffset(0, 0, 0, 0),
                new Color(0f, 0f, 0f, 0f));
            GateCheckUiFactory.Layout(dock.gameObject, 64f, 64f);
            Button briefingButton = GateCheckUiFactory.CreateButton(dock, "NewBriefingButton", "NEW BRIEFING", GateCheckTheme.Blue, Color.white, 18f);
            GateCheckUiFactory.Layout(briefingButton.gameObject, 60f, 64f);
            briefingButton.onClick.AddListener(OpenBriefing);
        }

        private void OpenBriefing()
        {
            UnityGameLog.Log("scene_load_requested", new Dictionary<string, object>
            {
                { "from", "Results" },
                { "to", briefingSceneName }
            });
            SceneManager.LoadScene(briefingSceneName);
        }

        private void DrawRunSummary()
        {
            RectTransform card = CreateCard("Run", GateCheckTheme.Mint);

            if (result == null)
            {
                GateCheckUiFactory.CreateText(card, "NoRun", "No completed shift yet.", 14f, GateCheckTheme.MutedText);
                return;
            }

            AddMetric(card, "Score", result.Score.ToString());
            AddMetric(card, "Processed", result.Processed.ToString());
            AddMetric(card, "Correct", result.Correct.ToString());
            AddMetric(card, "Citations", result.Citations.ToString());
            AddMetric(card, "Best streak", result.BestStreak.ToString());
            AddMetric(card, "Memory", result.NBackCorrect + "/" + result.NBackTotal);
            AddMetric(card, "Correct detains", result.CorrectDetains.ToString());
            AddMetric(card, "Quarantine solved", result.SolvedQuarantineCase ? "yes" : "no");
            AddMetric(card, "Train correct", result.CorrectTrainCases.ToString());
            AddMetric(card, "Cruise correct", result.CorrectCruiseCases.ToString());
            AddMetric(card, "Alert correct", result.CorrectAlertCases.ToString());
            AddMetric(card, "Quarantine correct", result.CorrectQuarantineCases.ToString());
        }

        private void DrawProgressSummary()
        {
            RectTransform card = CreateCard("Progress", GateCheckTheme.Amber);

            if (progress == null)
            {
                GateCheckUiFactory.CreateText(card, "ProgressMissing", GateCheckSession.LastProgressMessage ?? "Progress unavailable.", 14f, GateCheckTheme.MutedText);
                return;
            }

            AddMetric(card, "Best score", progress.BestScore.ToString());
            AddMetric(card, "Total runs", progress.TotalRuns.ToString());
            AddMetric(card, "Total processed", progress.TotalProcessed.ToString());
            AddMetric(card, "Badges", FormatBadges(progress.UnlockedBadges));

            if (!string.IsNullOrWhiteSpace(GateCheckSession.LastProgressMessage))
            {
                TMP_Text message = GateCheckUiFactory.CreateText(card, "ProgressMessage", GateCheckSession.LastProgressMessage, 13f, GateCheckTheme.MutedText);
                message.overflowMode = TextOverflowModes.Overflow;
            }
        }

        private void AddMetric(Transform parent, string label, string value)
        {
            RectTransform row = GateCheckUiFactory.CreateHorizontalGroup(parent, label.Replace(" ", string.Empty) + "Metric", 8f, new RectOffset(0, 0, 0, 0));
            GateCheckUiFactory.Layout(row.gameObject, 28f, -1f);
            TMP_Text labelText = GateCheckUiFactory.CreateText(row, "Label", label.ToUpperInvariant(), 12f, GateCheckTheme.MutedText, FontStyles.Bold);
            GateCheckUiFactory.Layout(labelText.gameObject, -1f, -1f, -1f, 116f, 122f);
            TMP_Text valueText = GateCheckUiFactory.CreateText(row, "Value", value, 15f, GateCheckTheme.Text, FontStyles.Bold);
            valueText.overflowMode = TextOverflowModes.Overflow;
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

        private static string FormatBadges(List<string> badges)
        {
            if (badges == null || badges.Count == 0)
            {
                return "none yet";
            }

            return string.Join(", ", badges.ToArray());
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
