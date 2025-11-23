using OpenCvSharp;

namespace OCRApp
{
    public class RotationManager
    {
        public static double RotatedAngle(string imagePath)
        {
            Mat src = Cv2.ImRead(imagePath, ImreadModes.Grayscale);
            Mat edges = new Mat();
            Cv2.Canny(src, edges, 50, 150);

            // Detect lines
            LineSegmentPoint[] lines = Cv2.HoughLinesP(edges, 1, Math.PI / 180, 100, 50, 10);

            double angleSum = 0;
            int count = 0;
            foreach (var line in lines)
            {
                double angle = Math.Atan2(line.P2.Y - line.P1.Y, line.P2.X - line.P1.X) * 180.0 / Math.PI;
                if (Math.Abs(angle) < 45) // ignore near-vertical lines
                {
                    angleSum += angle;
                    count++;
                }
            }

            double avgAngle = count > 0 ? angleSum / count : 0;
            return avgAngle;
        }
    }
}
