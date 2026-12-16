using HikeConnect.Core.Dtos;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    /// <summary>Администрирование пользователей и ролей (Р1 2.3, Р2 F1).</summary>
    public interface IAdminService
    {
        Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(string? search, CancellationToken ct = default);
        Task<ServiceResult<AdminUserDto>> SetRoleAsync(Guid actorId, Guid userId, string role, bool assign, CancellationToken ct = default);
        Task<ServiceResult<bool>> DeleteUserAsync(Guid actorId, Guid userId, CancellationToken ct = default);
    }
}
