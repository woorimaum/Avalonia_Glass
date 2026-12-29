namespace AvaloniaGlass.Features.Motion
{
    /// <summary>
    /// 감쇠 스프링의 성질.
    /// </summary>
    /// <param name="Omega">속도 (rad/s).</param>
    /// <param name="Zeta">감쇠비. 1 미만이면 목표를 지나쳤다가 돌아온다.</param>
    public readonly record struct SpringSpec(double Omega, double Zeta);
}
