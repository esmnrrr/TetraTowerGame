namespace Game.Domain.Progression
{
    public interface ILevelGoal
    {
        bool IsReached();
        string ProgressText { get; }   // HUD'da gösterilecek: "PIECES 3 / 10" veya "HEIGHT 2.4 / 8.0"
    }
}