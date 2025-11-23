using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OCRApp
{
    public class CustomTextInfo
    {
        public CustomTextInfo()
        {
            Text = "";
        }
        public CustomTextInfo(CustomTextInfo s) : this()
        {
            Text = s.Text;
            X1 = s.X1;
            Y1 = s.Y1;
            X2 = s.X2;
            Y2 = s.Y2;
        }

        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
        public string Text { get; set; }

        public double WidthPerChar()
        {
            if (Text.Length == 0)
                return 0;
            return (X2 - X1) / Text.Length;
        }

        public double Height()
        {
            return Y2 - Y1;
        }

        public bool VeryClose(double a, double b)
        {
            var w = WidthPerChar();
            return Math.Abs(b - a) < w / 4;
        }

        public bool IsOverlapY(CustomTextInfo other)
        {
            //if (other.X1 > this.X2 || other.X2 < this.X1)
            //    return false;

            // Check if one box is completely above or below the other
            if (other.Y1 > this.Y2 || other.Y2 < this.Y1)
                return false;

            // If neither case is true, boxes overlap
            return true;
        }

        public bool IsNextWord(CustomTextInfo other)
        {
            if (IsOverlapY(other))
            {
                if (VeryClose(this.X2 + this.WidthPerChar(), other.X1)
                    || VeryClose(this.X1, other.X2 + this.WidthPerChar()))
                {
                    if (other.Text.Length > other.Text.TrimStart().Length + 2)
                        return false;
                    return true;
                }
            }

            return false;
        }

        public bool IsSameWord(CustomTextInfo other)
        {
            if (this.Text.EndsWith(" "))
            {
                if (other.Text.StartsWith(" "))
                {
                    return false;
                }
            }

            //if (IsOverlapY(other))
            //{
            //    if (VeryClose(this.X2, other.X1)
            //        || VeryClose(this.X1, other.X2))
            //        return true;
            //}

            return false;
        }

        public void Union(CustomTextInfo other, bool withSpace = false)
        {
            if (this.X1 < other.X1)
            {
                if (withSpace)
                    this.Text += " ";
                this.Text += other.Text;
            }
            else
            {
                var text = other.Text;
                if (withSpace)
                    text += " ";
                this.Text = text + this.Text;
            }

            if (string.Equals(this.Text, "Repayment"))
            {
            }

            this.X1 = Math.Min(this.X1, other.X1);
            this.Y1 = Math.Min(this.Y1, other.Y1);
            this.X2 = Math.Max(this.X2, other.X2);
            this.Y2 = Math.Max(this.Y2, other.Y2);
        }

        public override string ToString()
        {
            return $"[{X1},{Y1}] [{X2},{Y2}] [{(int)(X2 - X1)},{(int)(Y2 - Y1)}] {this.Text}";
        }
    }

}
