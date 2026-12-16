using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface ICrmOutboxRepository
    {
        Task<CrmOutboxMessage?> AddAsync(CrmOutboxMessage message, CancellationToken ct = default);

        /// <summary>Записи, готовые к отправке: Pending и NextAttemptAt не в будущем, в порядке создания.</summary>
        Task<IReadOnlyList<CrmOutboxMessage>> GetDueAsync(DateTime nowUtc, int take, CancellationToken ct = default);

        Task<CrmOutboxMessage?> UpdateAsync(CrmOutboxMessage message, CancellationToken ct = default);
    }
}
