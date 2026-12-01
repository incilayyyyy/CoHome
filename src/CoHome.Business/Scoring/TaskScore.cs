namespace CoHome.Business.Scoring;

/// <summary>
/// Görev düzeni: (zamanında tamamlanan puan + 0,5 × geç tamamlanan puan) / atanan toplam puan.
/// Hiç görev atanmadıysa 1.
/// </summary>
public class TaskScore : IScoreComponent
{
    public TaskScore(decimal weight = 0.4m) => Weight = weight;

    public string Name => "Görev";

    public decimal Weight { get; }

    public decimal Calculate(ScoreContext context)
    {
        if (context.AssignedPoints <= 0)
            return 1m;

        var earned = context.OnTimePoints + 0.5m * context.LatePoints;
        return Math.Clamp(earned / context.AssignedPoints, 0m, 1m);
    }
}
