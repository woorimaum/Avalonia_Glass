namespace AvaloniaGlass.Features.Motion
{
    /// <summary>보간 함수 모음.</summary>
    public static class Curve
    {
        public static double Lerp(double from, double to, double amount)
        {
            return from + (to - from) * amount;
        }

        public static double Saturate(double value)
        {
            return Math.Clamp(value, 0, 1);
        }

        public static double SmoothStep(double from, double to, double value)
        {
            double ratio = Saturate((value - from) / (to - from));
            return ratio * ratio * (3 - 2 * ratio);
        }

        /// <summary>목표로 지수적으로 다가간다. rate 가 클수록 빠르다.</summary>
        public static double Approach(double value, double target, double rate, double deltaSeconds)
        {
            return target + (value - target) * Math.Exp(-rate * deltaSeconds);
        }

        /// <summary>CSS cubic-bezier() 와 같은 곡선. 이분법으로 푼다.</summary>
        public static double Bezier(double x1, double y1, double x2, double y2, double value)
        {
            if (value <= 0)
            {
                return 0;
            }

            if (value >= 1)
            {
                return 1;
            }

            double low = 0;
            double high = 1;
            for (int i = 0; i < 24; i++)
            {
                double middle = (low + high) / 2;
                if (BezierAxis(middle, x1, x2) < value)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            return BezierAxis((low + high) / 2, y1, y2);
        }

        private static double BezierAxis(double time, double first, double second)
        {
            double rest = 1 - time;
            return 3 * rest * rest * time * first + 3 * rest * time * time * second + time * time * time;
        }
    }
}
