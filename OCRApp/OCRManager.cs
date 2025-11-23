using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace OCRApp
{
    public class OCRManager
    {
        public async Task<string> ScanAsync(string imagePath, bool isRotate)
        {
            if (!File.Exists(imagePath))
            {
                Console.WriteLine("Image not found: " + imagePath);
                return "";
            }

            // Load image bytes
            byte[] imageBytes = await File.ReadAllBytesAsync(imagePath);

            // Convert to IRandomAccessStream
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(imageBytes.AsBuffer());
            stream.Seek(0);

            //var decoder = await BitmapDecoder.CreateAsync(stream);
            //var originalBitmap = await decoder.GetSoftwareBitmapAsync();

            //var angle = RotationManager.RotatedAngle(imagePath);

            //BitmapRotation rotation = BitmapRotation.None;
            // Normalize angle to [-180, 180]
            //angle = ((angle + 180) % 360) - 180;

            //if (angle > 45 && angle <= 135)
            //{
            //    rotation = BitmapRotation.Clockwise90Degrees; // Rotate 90° right
            //}
            //else if (angle < -45 && angle >= -135)
            //{
            //    rotation = BitmapRotation.Clockwise270Degrees; // Rotate 270° left
            //}

            // Load original image into SoftwareBitmap
            var decoder = await BitmapDecoder.CreateAsync(stream);
            SoftwareBitmap bitmap = await decoder.GetSoftwareBitmapAsync();

            // Use padded bitmap
            var ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
            // Initialize OCR
            var result = await ocrEngine.RecognizeAsync(bitmap);

            if (IsTextCrazy(result))
            {
                bitmap = await decoder.GetSoftwareBitmapAsync(
                    decoder.BitmapPixelFormat,     // keep original pixel format
                    decoder.BitmapAlphaMode,       // keep original alpha
                    new BitmapTransform
                    {
                        Rotation = BitmapRotation.Clockwise90Degrees,       // only rotation, no scaling
                    },
                    ExifOrientationMode.IgnoreExifOrientation,
                    ColorManagementMode.DoNotColorManage
                );

                ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
                result = await ocrEngine.RecognizeAsync(bitmap);
            }

            int imageWidth = bitmap.PixelWidth;
            int imageHeight = bitmap.PixelHeight;

            var collected = new List<CustomTextInfo>();
            var lines = result.Lines.ToArray();
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var words = line.Words.ToArray();
                for (var j = 0; j < words.Length; j++)
                {
                    var word = words[j];
                    var x1 = word.BoundingRect.Left;
                    var x2 = word.BoundingRect.Right;
                    var y1 = word.BoundingRect.Top;
                    var y2 = word.BoundingRect.Bottom;

                    //int pageRotation = currentPage.GetRotation();

                    //// Adjust coordinates based on page rotation
                    //switch (pageRotation)
                    //{
                    //    case 90: // Page rotated 90° clockwise
                    //        float tempX1_90 = x1, tempX2_90 = x2;
                    //        x1 = y1;
                    //        y1 = pageWidth - tempX1_90;
                    //        x2 = y2;
                    //        y2 = pageWidth - tempX2_90;
                    //        break;
                    //    case 180: // Page rotated 180° (flipped)
                    //        x1 = pageWidth - x1;
                    //        y1 = pageHeight - y1;
                    //        x2 = pageWidth - x2;
                    //        y2 = pageHeight - y2;
                    //        break;
                    //    case 270: // Page rotated 270° counterclockwise
                    //        float tempX1_270 = x1, tempX2_270 = x2;
                    //        x1 = pageHeight - y1;
                    //        y1 = tempX1_270;
                    //        x2 = pageHeight - y2;
                    //        y2 = tempX2_270;
                    //        break;
                    //}

                    //var transformMatrix = renderInfo.GetGraphicsState().GetCtm();
                    //float angle = (float)Math.Atan2(transformMatrix.Get(2), transformMatrix.Get(0)) * (180 / (float)Math.PI);
                    //if (Math.Abs(angle) > 45)  // Assume 90-degree rotation
                    //{
                    //    var transformedX1 = -y1;
                    //    var transformedY1 = x1;
                    //    var transformedX2 = -y2;
                    //    var transformedY2 = x2;

                    //    x1 = transformedX1;
                    //    y1 = transformedY1;
                    //    x2 = transformedX2;
                    //    y2 = transformedY2;

                    //    isTextRotated = true;
                    //}

                    var c = new CustomTextInfo()
                    {
                        Text = word.Text,
                        X1 = x1,
                        Y1 = y1,
                        X2 = x2,
                        Y2 = y2
                    };

                    //_allWords = new List<CustomTextInfo>();
                    //if (_lastWord != null && _lastWord.IsSameWord(c))
                    //    _lastWord.Union(c);
                    //else
                    //{
                    //    _lastWord = new CustomTextInfo(c);
                    //    _allWords.Add(_lastWord);
                    //}

                    // Example customization: Add coordinates before text
                    //extractedText.AppendLine($"[{point00.Get(0)},{point01.Get(1)}] [{point10.Get(0)},{point11.Get(1)}] {text}");
                    collected.Add(c);
                }
            }

            //// Output text
            //Console.WriteLine("OCR Result:");
            //Console.WriteLine(result.Text);

            var text = GetResult(collected, imageWidth, imageHeight);

            return text;
        }

        bool IsTextCrazy(OcrResult result)
        {
            int count = 0;
            double totalSlope = 0;

            foreach (var line in result.Lines)
            {
                foreach (var word in line.Words)
                {
                    double dx = word.BoundingRect.Width;
                    double dy = word.BoundingRect.Height;
                    if (dx == 0) continue;
                    double slope = dy / dx;
                    totalSlope += slope;
                    count++;
                }
            }

            double avgSlope = count > 0 ? totalSlope / count : 0;
            return avgSlope > 0.7; // mostly vertical → crazy
        }

        private string GetResult(List<CustomTextInfo> collected, int pageWidth, int pageHeight)
        {
            if (collected.Count == 0)
                return "";

            var avgWidth = collected.OrderBy(c => c.WidthPerChar()).Skip(collected.Count / 2).Take(2).Average(c => c.WidthPerChar());
            var avgHeight = collected.OrderBy(c => c.Height()).Skip(collected.Count / 2).Take(2).Average(c => c.Height());

            //int pageRotation = currentPage.GetRotation();
            //switch (pageRotation)
            //{
            //    case 90: // Page rotated 90° clockwise
            //    case 270: // Page rotated 270° counterclockwise
            //        pageWidth = pageBox.GetHeight();
            //        pageHeight = pageBox.GetWidth();
            //        break;
            //}

            //if (isTextRotated)
            //{
            //    var temp = pageWidth;
            //    pageWidth = pageHeight;
            //    pageHeight = temp;
            //}

            var totalSpacesCount = (int)Math.Round(pageWidth / avgWidth);
            var totalSpaces = new string(' ', totalSpacesCount);

            CustomTextInfo smallWord = null;
            var smallWords = new List<CustomTextInfo>();
            foreach (var s in collected)
            {
                if (smallWord != null && smallWord.IsSameWord(s))
                    smallWord.Union(s);
                else
                {
                    smallWord = new CustomTextInfo(s);
                    smallWords.Add(smallWord);
                }
            }

            collected = smallWords;

            var Xsorted = smallWords
                .Where(c => !string.IsNullOrWhiteSpace(c.Text))
                .OrderBy(w => w.X1).ToList();
            var lines = new List<CustomTextInfo>();
            foreach (var s in Xsorted)
            {
                var firstWord = lines.FirstOrDefault(l => l.IsOverlapY(s));
                if (firstWord == null)
                {
                    var text = s.Text;

                    if (totalSpaces.Length > s.Text.Length)
                        text += new string(' ', totalSpaces.Length - s.Text.Length);

                    lines.Add(new CustomTextInfo()
                    {
                        Y1 = s.Y1,
                        Y2 = s.Y2,
                        X1 = s.X1,
                        X2 = s.X2,
                        Text = text
                    });
                }
            }

            var sorted = collected
                .Where(c => !string.IsNullOrWhiteSpace(c.Text))
                .OrderBy(c =>
                {
                    var line = lines.FirstOrDefault(l => l.IsOverlapY(c));
                    if (line == null)
                        return 0;
                    return line.Y1;
                })
                .ThenBy(c => c.X1).ToList();

            var words = new List<CustomTextInfo>();
            CustomTextInfo word = null;
            foreach (var s in sorted)
            {
                if (word != null && word.IsSameWord(s))
                    word.Union(s);
                else
                {
                    word = new CustomTextInfo(s);
                    words.Add(word);
                }
            }

            var rows = words.GroupBy(w =>
            {
                var line = lines.FirstOrDefault(l => l.IsOverlapY(w));
                return lines.IndexOf(line);
            })
                .OrderBy(g => lines[g.Key].Y1)
                .ToDictionary(g => lines[g.Key].Y1, g =>
                {
                    var line = lines[g.Key];
                    var items = g.OrderBy(i => i.X1).ToList();

                    var medWidth = items.OrderBy(i => i.WidthPerChar()).Skip(items.Count / 2).Take(2).Average(i => i.WidthPerChar());
                    var text = new string(' ', (int)Math.Round(pageWidth / medWidth));

                    var wordInLines = new List<CustomTextInfo>();
                    CustomTextInfo lastWord = null;
                    foreach (var s in items)
                    {
                        if (lastWord != null && lastWord.IsNextWord(s))
                            lastWord.Union(s, true);
                        else
                        {
                            lastWord = new CustomTextInfo(s);
                            wordInLines.Add(lastWord);
                        }
                    }

                    if (line.Text.Length > text.Length)
                        text = new string(' ', line.Text.Length);
                    for (var i = 0; i < wordInLines.Count; i++)
                    {
                        var s = wordInLines[i];

                        //using avgWidth here so the table info will be fit the correct space
                        int startIndex = (int)Math.Round(s.X1 / avgWidth);
                        int endIndex = (int)Math.Round(s.X2 / avgWidth);

                        if (startIndex < 0)
                        {
                            endIndex = endIndex - startIndex;
                            startIndex = 0;
                        }

                        if (endIndex > text.Length)
                            endIndex = text.Length - 1;

                        try
                        {
                            var value = s.Text;

                            var isNumeric = new Regex(@"^\(?[-]?(?:\d{1,3}(?:,\d{3})*|\d+)(?:\.\d+)?%?\)?\s?$|^(NA|N/A|-)\s?$").IsMatch(s.Text.TrimStart());
                            if (isNumeric)
                            {
                                value = value.TrimStart();
                                startIndex = endIndex - value.Length;
                            }
                            else if (new Regex(@"^\(?[-]?(?:\d{1,3}(?:,\d{3})*|\d+)(?:\.\d+)?%?\)?\s?$|^(NA|N/A|-)\s?$").IsMatch(s.Text.Trim()))
                            {
                            }

                            var occupiedSpace = text.Length > startIndex && startIndex > 0 ? text.Substring(startIndex - 1) : "";
                            if (!string.IsNullOrWhiteSpace(occupiedSpace))
                            {
                                occupiedSpace = occupiedSpace.TrimEnd();
                                startIndex += occupiedSpace.Length + 1;
                                endIndex += occupiedSpace.Length + 1;
                            }

                            string text0;
                            if (text.Length > startIndex && startIndex >= 0)
                            {
                                text0 = text.Substring(0, startIndex) + value;
                            }
                            else
                                text0 = text + value;

                            if (text.Length > text0.Length)
                                text = text0 + text.Substring(text0.Length);
                            else
                                text = text0;
                        }
                        catch (Exception ex)
                        {
                        }
                    }

                    return new { line.Y1, line.Y2, text };
                });

            var sb = new StringBuilder();
            var y1 = collected.Max(c => c.Y2);

            var minGap = avgHeight * 0.6f;

            foreach (var row in rows)
            {
                var y = y1 - row.Value.Y2;
                var spaces = (int)Math.Round((y - minGap) / (avgHeight));
                if (spaces > 0)
                {
                    //for (var i = 0; i < spaces; i++)
                    sb.AppendLine("");
                }
                else if (y > avgHeight)
                {
                    sb.AppendLine("");
                }

                y1 = row.Value.Y1;
                sb.AppendLine(row.Value.text);
            }

            var page = sb.ToString();

            return page;
        }
    }
}
