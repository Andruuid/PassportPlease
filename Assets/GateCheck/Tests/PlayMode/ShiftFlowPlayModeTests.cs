using System.Collections;
using System.Linq;
using GateCheck.Core;
using GateCheck.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GateCheck.Tests
{
    public sealed class ShiftFlowPlayModeTests
    {
        [SetUp]
        public void SetUp()
        {
            GateCheckSession.Clear();
        }

        [UnityTest]
        public IEnumerator ShiftSceneLoadsAndDisplaysFirstCase()
        {
            yield return LoadScene("Shift");

            ShiftController controller = UnityEngine.Object.FindAnyObjectByType<ShiftController>();

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.ActiveRun, Is.Not.Null);
            Assert.That(controller.CurrentCase, Is.Not.Null);
            Assert.That(controller.CurrentCase.Passenger.Name, Is.Not.Empty);
            Assert.That(controller.ActiveRun.CurrentIndex, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator ShiftSceneBuildsMobileUiHierarchy()
        {
            yield return LoadScene("Shift");
            yield return null;
            Canvas.ForceUpdateCanvases();

            ShiftController controller = UnityEngine.Object.FindAnyObjectByType<ShiftController>();
            GameObject dock = GameObject.Find("BottomActionDock");
            GameObject topBar = GameObject.Find("TopStatusBar");
            GameObject documentStack = GameObject.Find("DocumentStack");
            GameObject viewport = GameObject.Find("ShiftContentScroll/Viewport");

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.IsMobileUiBuiltForTests, Is.True);
            Assert.That(topBar, Is.Not.Null);
            Assert.That(dock, Is.Not.Null);
            Assert.That(documentStack, Is.Not.Null);
            Assert.That(viewport, Is.Not.Null);
            Assert.That(viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(controller.DocumentCardCountForTests, Is.GreaterThanOrEqualTo(3));

            Button[] dockButtons = dock.GetComponentsInChildren<Button>(true);
            Assert.That(dockButtons.Length, Is.GreaterThanOrEqualTo(7));
            for (int i = 0; i < dockButtons.Length; i++)
            {
                LayoutElement layout = dockButtons[i].GetComponent<LayoutElement>();
                Assert.That(layout, Is.Not.Null);
                Assert.That(Mathf.Max(layout.minHeight, layout.preferredHeight), Is.GreaterThanOrEqualTo(48f));
            }

            if (Screen.height >= Screen.width)
            {
                AssertPortraitLayoutBounds(topBar, GameObject.Find("ShiftContentScroll"), dock);
            }
        }

        [UnityTest]
        public IEnumerator ToolUseChangesUsedToolStateAndRevealsFeedback()
        {
            yield return LoadScene("Shift");
            ShiftController controller = UnityEngine.Object.FindAnyObjectByType<ShiftController>();

            int safety = 0;
            while (!controller.CurrentCase.Violations.Any(violation => violation.RevealTool == ToolType.Scanner))
            {
                controller.SubmitDecisionForTests(controller.CurrentCase.ExpectedDecision);
                safety++;
                Assert.That(safety, Is.LessThan(12));
            }

            CheckFeedback hidden = controller.ActiveRun.SelectCheck(CheckKey.Luggage);
            controller.UseToolForTests(ToolType.Scanner);
            CheckFeedback revealed = controller.ActiveRun.SelectCheck(CheckKey.Luggage);

            Assert.That(controller.UsedToolCount, Is.EqualTo(1));
            Assert.That(hidden.Status, Is.EqualTo(CheckFeedbackStatus.Hidden));
            Assert.That(revealed.Status, Is.EqualTo(CheckFeedbackStatus.Mismatch));
        }

        [UnityTest]
        public IEnumerator DecisionAdvancesToNextCase()
        {
            yield return LoadScene("Shift");
            ShiftController controller = UnityEngine.Object.FindAnyObjectByType<ShiftController>();
            string firstCaseId = controller.CurrentCase.Id;

            controller.SubmitDecisionForTests(controller.CurrentCase.ExpectedDecision);

            Assert.That(controller.ActiveRun.Processed, Is.EqualTo(1));
            Assert.That(controller.ActiveRun.CurrentIndex, Is.EqualTo(1));
            Assert.That(controller.CurrentCase.Id, Is.Not.EqualTo(firstCaseId));
        }

        [UnityTest]
        public IEnumerator TimerEndingRoutesToResultsScene()
        {
            yield return LoadScene("Shift");
            ShiftController controller = UnityEngine.Object.FindAnyObjectByType<ShiftController>();

            controller.ForceEndShiftForTests();
            yield return null;

            ResultsController results = UnityEngine.Object.FindAnyObjectByType<ResultsController>();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Results"));
            Assert.That(results, Is.Not.Null);
            Assert.That(results.SummaryTextForTests, Does.Contain("Processed"));
            Assert.That(results.SummaryTextForTests, Does.Contain("Score"));
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            while (!operation.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        private static void AssertPortraitLayoutBounds(GameObject topBar, GameObject content, GameObject dock)
        {
            Rect topRect = GetScreenRect(topBar);
            Rect contentRect = GetScreenRect(content);
            Rect dockRect = GetScreenRect(dock);

            AssertRectInsideScreen("TopStatusBar", topRect);
            AssertRectInsideScreen("ShiftContentScroll", contentRect);
            AssertRectInsideScreen("BottomActionDock", dockRect);
            Assert.That(dockRect.yMax, Is.LessThanOrEqualTo(contentRect.yMin + 2f));
            Assert.That(contentRect.yMax, Is.LessThanOrEqualTo(topRect.yMin + 2f));
        }

        private static Rect GetScreenRect(GameObject gameObject)
        {
            Assert.That(gameObject, Is.Not.Null);
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            Assert.That(rectTransform, Is.Not.Null);

            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, corners[i]);
                minX = Mathf.Min(minX, screenPoint.x);
                minY = Mathf.Min(minY, screenPoint.y);
                maxX = Mathf.Max(maxX, screenPoint.x);
                maxY = Mathf.Max(maxY, screenPoint.y);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static void AssertRectInsideScreen(string name, Rect rect)
        {
            const float tolerance = 2f;
            Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-tolerance), name + " left edge is outside the screen.");
            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(-tolerance), name + " bottom edge is outside the screen.");
            Assert.That(rect.xMax, Is.LessThanOrEqualTo(Screen.width + tolerance), name + " right edge is outside the screen.");
            Assert.That(rect.yMax, Is.LessThanOrEqualTo(Screen.height + tolerance), name + " top edge is outside the screen.");
            Assert.That(rect.width, Is.GreaterThan(0f), name + " width should be positive.");
            Assert.That(rect.height, Is.GreaterThan(0f), name + " height should be positive.");
        }

    }
}
