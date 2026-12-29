namespace AvaloniaGlass.Features.Motion
{
    /// <summary>
    /// 해석해로 푸는 감쇠 스프링. 프레임 간격이 들쭉날쭉해도 발산하지 않는다.
    /// </summary>
    public sealed class Spring
    {
        public Spring(double value = 0)
        {
            Value = value;
        }

        public double Value { get; set; }

        public double Velocity { get; set; }

        /// <summary>
        /// target 쪽으로 한 프레임 나아간다. 아직 움직이는 중이면 true.
        /// </summary>
        public bool Step(double target, SpringSpec spec, double deltaSeconds)
        {
            double omega = spec.Omega;
            double zeta = spec.Zeta;
            double distance = Value - target;

            if (zeta > 0.9995)
            {
                double slope = Velocity + omega * distance;
                double decay = Math.Exp(-omega * deltaSeconds);
                Value = target + (distance + slope * deltaSeconds) * decay;
                Velocity = (Velocity - omega * slope * deltaSeconds) * decay;
            }
            else
            {
                double damped = omega * Math.Sqrt(1 - zeta * zeta);
                double slope = (Velocity + zeta * omega * distance) / damped;
                double decay = Math.Exp(-zeta * omega * deltaSeconds);
                double cos = Math.Cos(damped * deltaSeconds);
                double sin = Math.Sin(damped * deltaSeconds);
                double offset = (distance * cos + slope * sin) * decay;
                Value = target + offset;
                Velocity = decay * damped * (slope * cos - distance * sin) - zeta * omega * offset;
            }

            // 픽셀 단위 스프링이 보이지 않는 꼬리로 계속 도는 일이 없게 목표 크기에 비례해 끊는다.
            double scale = Math.Max(1, Math.Abs(target));
            if (Math.Abs(Value - target) < 5e-4 * scale && Math.Abs(Velocity) < 0.005 * scale)
            {
                SnapTo(target);
                return false;
            }

            return true;
        }

        public void SnapTo(double value)
        {
            Value = value;
            Velocity = 0;
        }
    }
}
