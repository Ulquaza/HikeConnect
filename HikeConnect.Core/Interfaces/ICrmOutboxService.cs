namespace HikeConnect.Core.Interfaces
{
    /// <summary>Очередь синхронизации профиля с CRM: постановка после сохранения профиля и обработка воркером.</summary>
    public interface ICrmOutboxService
    {
        Task EnqueueProfileAsync(Guid userId, Guid profileId, CancellationToken ct = default);

        /// <summary>Обрабатывает пачку готовых записей очереди. Возвращает количество обработанных записей.</summary>
        Task<int> ProcessDueAsync(CancellationToken ct = default);
    }
}
