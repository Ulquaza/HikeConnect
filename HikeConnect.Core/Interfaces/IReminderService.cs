namespace HikeConnect.Core.Interfaces
{
    /// <summary>Формирование напоминаний In-app: незавершённый опрос и не оставленный отзыв (Р4 2.3, 4.3).</summary>
    public interface IReminderService
    {
        Task<int> ProcessRemindersAsync(CancellationToken ct = default);
    }
}
