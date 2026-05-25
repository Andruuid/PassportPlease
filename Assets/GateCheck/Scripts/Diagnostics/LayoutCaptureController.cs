using System;
using System.Collections;
using System.IO;
using GateCheck.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GateCheck.Diagnostics
{
    internal sealed class LayoutCaptureController : MonoBehaviour
    {
        private const string CaptureArg = "-gateCheckCaptureLayout";
        private const string ExpectedWidthArg = "-gateCheckExpectedWidth";
        private const string ExpectedHeightArg = "-gateCheckExpectedHeight";
        private const string OutputArg = "-gateCheckCaptureOutput";
        private const string SceneName = "Shift";

        private static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (initialized || !HasArgument(CaptureArg))
            {
                return;
            }

            initialized = true;
            GameObject runner = new GameObject("LayoutCaptureController");
            DontDestroyOnLoad(runner);
            runner.AddComponent<LayoutCaptureController>();
        }

        private IEnumerator Start()
        {
            int expectedWidth = GetIntArgument(ExpectedWidthArg, MobileLayoutProfile.ReferenceWidth);
            int expectedHeight = GetIntArgument(ExpectedHeightArg, MobileLayoutProfile.ReferenceHeight);
            string outputDirectory = GetStringArgument(OutputArg, Path.Combine(Application.dataPath, "..", "LayoutScreenshots"));
            string screenshotPath = Path.Combine(outputDirectory, "shift-" + expectedWidth + "x" + expectedHeight + ".png");

            Debug.Log("GateCheck layout capture requested at " + expectedWidth + "x" + expectedHeight);
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.SetResolution(expectedWidth, expectedHeight, false);

            yield return WaitForResolution(expectedWidth, expectedHeight);
            if (!MatchesResolution(expectedWidth, expectedHeight))
            {
                Fail("Expected " + expectedWidth + "x" + expectedHeight + " but player is " + Screen.width + "x" + Screen.height, outputDirectory);
                yield break;
            }

            GateCheckSession.PrepareDefaultShift();
            if (SceneManager.GetActiveScene().name != SceneName)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(SceneName);
                while (load != null && !load.isDone)
                {
                    yield return null;
                }
            }

            ShiftController controller = null;
            for (int i = 0; i < 120; i++)
            {
                controller = FindAnyObjectByType<ShiftController>();
                if (controller != null && controller.IsMobileUiBuiltForTests)
                {
                    break;
                }

                yield return null;
            }

            if (controller == null || !controller.IsMobileUiBuiltForTests)
            {
                Fail("Shift scene did not build the mobile UI hierarchy.", outputDirectory);
                yield break;
            }

            yield return WaitForStableUi();
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();

            string layoutError = ValidateLayout();
            if (!string.IsNullOrEmpty(layoutError))
            {
                Fail(layoutError, outputDirectory);
                yield break;
            }

            Directory.CreateDirectory(outputDirectory);
            string failurePath = Path.Combine(outputDirectory, "layout-capture-failed.txt");
            if (File.Exists(failurePath))
            {
                File.Delete(failurePath);
            }

            if (File.Exists(screenshotPath))
            {
                File.Delete(screenshotPath);
            }

            Texture2D screenshot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            screenshot.Apply();
            if (!HasVisibleContentPixels(screenshot, GetScreenRect(GameObject.Find("ShiftContentScroll"))))
            {
                Destroy(screenshot);
                Fail("Captured content area appears blank.", outputDirectory);
                yield break;
            }

            File.WriteAllBytes(screenshotPath, screenshot.EncodeToPNG());
            Destroy(screenshot);

            File.WriteAllText(Path.Combine(outputDirectory, "shift-" + expectedWidth + "x" + expectedHeight + ".txt"), "PASS " + Screen.width + "x" + Screen.height);
            Debug.Log("GateCheck layout capture wrote " + screenshotPath);
            Application.Quit(0);
        }

        private static IEnumerator WaitForStableUi()
        {
            float endTime = Time.realtimeSinceStartup + 0.35f;
            while (Time.realtimeSinceStartup < endTime)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitForResolution(int expectedWidth, int expectedHeight)
        {
            for (int i = 0; i < 180; i++)
            {
                if (MatchesResolution(expectedWidth, expectedHeight))
                {
                    yield break;
                }

                yield return null;
            }
        }

        private static bool MatchesResolution(int expectedWidth, int expectedHeight)
        {
            return Mathf.Abs(Screen.width - expectedWidth) <= 2 && Mathf.Abs(Screen.height - expectedHeight) <= 2;
        }

        private static string ValidateLayout()
        {
            GameObject topBar = GameObject.Find("TopStatusBar");
            GameObject content = GameObject.Find("ShiftContentScroll");
            GameObject dock = GameObject.Find("BottomActionDock");
            GameObject documentStack = GameObject.Find("DocumentStack");

            if (topBar == null || content == null || dock == null || documentStack == null)
            {
                return "Missing expected Shift UI object.";
            }

            string topError = ValidateInsideScreen("TopStatusBar", GetScreenRect(topBar));
            string contentError = ValidateInsideScreen("ShiftContentScroll", GetScreenRect(content));
            string dockError = ValidateInsideScreen("BottomActionDock", GetScreenRect(dock));
            if (!string.IsNullOrEmpty(topError))
            {
                return topError;
            }

            if (!string.IsNullOrEmpty(contentError))
            {
                return contentError;
            }

            if (!string.IsNullOrEmpty(dockError))
            {
                return dockError;
            }

            Rect topRect = GetScreenRect(topBar);
            Rect contentRect = GetScreenRect(content);
            Rect dockRect = GetScreenRect(dock);
            if (dockRect.yMax > contentRect.yMin + 2f)
            {
                return "BottomActionDock overlaps ShiftContentScroll.";
            }

            if (contentRect.yMax > topRect.yMin + 2f)
            {
                return "ShiftContentScroll overlaps TopStatusBar.";
            }

            Button[] dockButtons = dock.GetComponentsInChildren<Button>(true);
            if (dockButtons.Length < 7)
            {
                return "BottomActionDock has fewer than seven action buttons.";
            }

            for (int i = 0; i < dockButtons.Length; i++)
            {
                LayoutElement layout = dockButtons[i].GetComponent<LayoutElement>();
                if (layout == null || Mathf.Max(layout.minHeight, layout.preferredHeight) < MobileLayoutProfile.RequiredTouchHeight)
                {
                    return dockButtons[i].name + " is below the required touch height.";
                }
            }

            return string.Empty;
        }

        private static bool HasVisibleContentPixels(Texture2D screenshot, Rect contentRect)
        {
            int minX = Mathf.Clamp(Mathf.CeilToInt(contentRect.xMin) + 8, 0, screenshot.width - 1);
            int maxX = Mathf.Clamp(Mathf.FloorToInt(contentRect.xMax) - 8, 0, screenshot.width - 1);
            int minY = Mathf.Clamp(Mathf.CeilToInt(contentRect.yMin) + 8, 0, screenshot.height - 1);
            int maxY = Mathf.Clamp(Mathf.FloorToInt(contentRect.yMax) - 8, 0, screenshot.height - 1);
            int visiblePixels = 0;

            for (int y = minY; y <= maxY; y += 4)
            {
                for (int x = minX; x <= maxX; x += 4)
                {
                    Color32 pixel = screenshot.GetPixel(x, y);
                    if (pixel.r > 48 || pixel.g > 48 || pixel.b > 48)
                    {
                        visiblePixels++;
                        if (visiblePixels > 12)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static Rect GetScreenRect(GameObject gameObject)
        {
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                return Rect.zero;
            }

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

        private static string ValidateInsideScreen(string name, Rect rect)
        {
            const float tolerance = 2f;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return name + " has a non-positive size.";
            }

            if (rect.xMin < -tolerance || rect.yMin < -tolerance || rect.xMax > Screen.width + tolerance || rect.yMax > Screen.height + tolerance)
            {
                return name + " is outside the screen. Rect=" + rect + " Screen=" + Screen.width + "x" + Screen.height;
            }

            return string.Empty;
        }

        private static void Fail(string message, string outputDirectory)
        {
            Debug.LogError("GateCheck layout capture failed: " + message);
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(Path.Combine(outputDirectory, "layout-capture-failed.txt"), message);
            Application.Quit(1);
        }

        private static bool HasArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetIntArgument(string name, int fallback)
        {
            string value = GetStringArgument(name, string.Empty);
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }

        private static string GetStringArgument(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return fallback;
        }
    }
}
