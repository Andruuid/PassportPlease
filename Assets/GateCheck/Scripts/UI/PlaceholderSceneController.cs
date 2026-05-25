using System.Collections.Generic;
using GateCheck.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateCheck.UI
{
    public sealed class PlaceholderSceneController : MonoBehaviour
    {
        [SerializeField] private string sceneTitle = "GateCheck";
        [SerializeField] private string sceneMessage = "Phase 0 placeholder scene.";
        [SerializeField] private string nextSceneName = string.Empty;
        [SerializeField] private bool showNextButton = true;

        private RectTransform uiRoot;

        private void OnEnable()
        {
            UnityGameLog.Log("placeholder_scene_enabled", new Dictionary<string, object>
            {
                { "scene", SceneManager.GetActiveScene().name },
                { "title", sceneTitle }
            });
            BuildUi();
        }

        private void BuildUi()
        {
            if (uiRoot != null)
            {
                Destroy(uiRoot.gameObject);
            }

            MobileLayoutMetrics metrics = MobileLayoutProfile.CalculateForScreenPixels(Screen.width, Screen.height);

            uiRoot = GateCheckUiFactory.CreateCanvas("PlaceholderCanvas", transform);
            RectTransform safeFrame = GateCheckUiFactory.CreateVerticalGroup(
                uiRoot,
                "PlaceholderSafeFrame",
                12f,
                new RectOffset(metrics.Margin, metrics.Margin, metrics.Margin, metrics.Margin),
                GateCheckTheme.Background);
            GateCheckUiFactory.Stretch(safeFrame);
            safeFrame.gameObject.AddComponent<MobileSafeAreaFitter>();

            RectTransform spacerTop = GateCheckUiFactory.CreateEmpty(safeFrame, "TopSpacer");
            GateCheckUiFactory.Layout(spacerTop.gameObject, 20f, 20f, 1f);

            RectTransform card = GateCheckUiFactory.CreateVerticalGroup(
                safeFrame,
                "PlaceholderCard",
                8f,
                new RectOffset(14, 14, 14, 14),
                GateCheckTheme.ConsoleRaised);
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(GateCheckTheme.Blue.r, GateCheckTheme.Blue.g, GateCheckTheme.Blue.b, 0.38f);
            outline.effectDistance = new Vector2(2f, -2f);

            GateCheckUiFactory.CreateText(card, "Title", sceneTitle, 28f, GateCheckTheme.Text, FontStyles.Bold, TextAlignmentOptions.Center);
            GateCheckUiFactory.CreateText(card, "Message", sceneMessage, 15f, GateCheckTheme.MutedText, FontStyles.Normal, TextAlignmentOptions.Center);
            GateCheckUiFactory.CreateText(card, "LogPath", "Log: " + (UnityGameLog.CurrentLogPath ?? "not initialized"), 11f, GateCheckTheme.MutedText, FontStyles.Normal, TextAlignmentOptions.Center);

            if (showNextButton && !string.IsNullOrWhiteSpace(nextSceneName))
            {
                Button button = GateCheckUiFactory.CreateButton(card, "OpenNextButton", "OPEN " + nextSceneName.ToUpperInvariant(), GateCheckTheme.Blue, Color.white, 16f);
                GateCheckUiFactory.Layout(button.gameObject, 58f, 60f);
                button.onClick.AddListener(OpenNextScene);
            }

            RectTransform spacerBottom = GateCheckUiFactory.CreateEmpty(safeFrame, "BottomSpacer");
            GateCheckUiFactory.Layout(spacerBottom.gameObject, 20f, 20f, 1f);
        }

        private void OpenNextScene()
        {
            UnityGameLog.Log("scene_load_requested", new Dictionary<string, object>
            {
                { "from", SceneManager.GetActiveScene().name },
                { "to", nextSceneName }
            });
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
