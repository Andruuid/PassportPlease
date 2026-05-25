using System;

namespace GateCheck.UI
{
    public sealed class MobileLayoutMetrics
    {
        public int Width;
        public int Height;
        public int SafeTop;
        public int SafeBottom;
        public int Margin;
        public int TopBarHeight;
        public int DockHeight;
        public int MinTouchHeight;
        public int ContentHeight;
        public int DocumentMinWidth;
        public bool FitsCriticalControls;
    }

    public static class MobileLayoutProfile
    {
        public const int ReferenceWidth = 390;
        public const int ReferenceHeight = 844;
        public const int RequiredTouchHeight = 48;

        public static MobileLayoutMetrics CalculateForScreenPixels(int pixelWidth, int pixelHeight, int safeTopPixels = 0, int safeBottomPixels = 0)
        {
            if (pixelWidth <= 0 || pixelHeight <= 0)
            {
                return Calculate(ReferenceWidth, ReferenceHeight, safeTopPixels, safeBottomPixels);
            }

            double widthScale = pixelWidth / (double)ReferenceWidth;
            double heightScale = pixelHeight / (double)ReferenceHeight;
            double canvasScale = Math.Pow(widthScale, 0.5d) * Math.Pow(heightScale, 0.5d);
            if (canvasScale <= 0d)
            {
                canvasScale = 1d;
            }

            int canvasWidth = Math.Max(1, (int)Math.Round(pixelWidth / canvasScale));
            int canvasHeight = Math.Max(1, (int)Math.Round(pixelHeight / canvasScale));
            int safeTop = Math.Max(0, (int)Math.Round(safeTopPixels / canvasScale));
            int safeBottom = Math.Max(0, (int)Math.Round(safeBottomPixels / canvasScale));
            return Calculate(canvasWidth, canvasHeight, safeTop, safeBottom);
        }

        public static MobileLayoutMetrics Calculate(int width, int height, int safeTop = 0, int safeBottom = 0)
        {
            int usableWidth = Math.Max(320, width);
            int usableHeight = Math.Max(568, height);
            int margin = usableWidth <= 360 ? 8 : 10;
            int topBar = usableHeight <= 700 ? 54 : 58;
            int dock = usableHeight <= 700 ? 148 : 166;
            int verticalSpacing = 16;
            int content = usableHeight - safeTop - safeBottom - margin * 2 - verticalSpacing - topBar - dock;

            return new MobileLayoutMetrics
            {
                Width = usableWidth,
                Height = usableHeight,
                SafeTop = safeTop,
                SafeBottom = safeBottom,
                Margin = margin,
                TopBarHeight = topBar,
                DockHeight = dock,
                MinTouchHeight = RequiredTouchHeight,
                ContentHeight = Math.Max(220, content),
                DocumentMinWidth = Math.Max(296, usableWidth - margin * 2),
                FitsCriticalControls = content >= 220 && topBar >= RequiredTouchHeight && dock >= RequiredTouchHeight * 3
            };
        }
    }
}
