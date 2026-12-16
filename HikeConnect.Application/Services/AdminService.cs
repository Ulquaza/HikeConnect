using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using HikeConnect.Core.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Application.Services
{
    public class AdminService : IAdminService
    {
        private const int MaxUsersInList = 200;

        private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase) { RoleNames.Hiker, RoleNames.Admin };

        private readonly UserManager<User> _userManager;

        public AdminService(UserManager<User> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(string? search, CancellationToken ct = default)
        {
            var query = _userManager.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(user =>
                    (user.UserName != null && user.UserName.Contains(term)) ||
                    (user.Email != null && user.Email.Contains(term)) ||
                    user.FullName.Contains(term));
            }

            var users = await query.OrderBy(user => user.UserName).Take(MaxUsersInList).ToListAsync(ct);
            var result = new List<AdminUserDto>(users.Count);

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                result.Add(MapToDto(user, roles));
            }

            return result;
        }

        public async Task<ServiceResult<AdminUserDto>> SetRoleAsync(Guid actorId, Guid userId, string role, bool assign, CancellationToken ct = default)
        {
            if (actorId == Guid.Empty || userId == Guid.Empty || string.IsNullOrWhiteSpace(role))
                return ServiceResult<AdminUserDto>.Fail(ServiceError.BadRequest);

            var roleName = role.Trim();
            if (!AllowedRoles.Contains(roleName))
                return ServiceResult<AdminUserDto>.Fail(ServiceError.BadRequest);

            var normalizedRole = AllowedRoles.First(allowed => string.Equals(allowed, roleName, StringComparison.OrdinalIgnoreCase));
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return ServiceResult<AdminUserDto>.Fail(ServiceError.NotFound);

            var isAdminRole = string.Equals(normalizedRole, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);

            // Админ не может снять роль Admin с самого себя — иначе можно остаться без администраторов.
            if (!assign && actorId == userId && isAdminRole)
                return ServiceResult<AdminUserDto>.Fail(ServiceError.Conflict);

            var isInRole = await _userManager.IsInRoleAsync(user, normalizedRole);
            if (assign && !isInRole)
            {
                var addResult = await _userManager.AddToRoleAsync(user, normalizedRole);
                if (!addResult.Succeeded)
                    return ServiceResult<AdminUserDto>.Fail(ServiceError.Conflict);
            }
            else if (!assign && isInRole)
            {
                var removeResult = await _userManager.RemoveFromRoleAsync(user, normalizedRole);
                if (!removeResult.Succeeded)
                    return ServiceResult<AdminUserDto>.Fail(ServiceError.Conflict);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return ServiceResult<AdminUserDto>.Ok(MapToDto(user, roles));
        }

        public async Task<ServiceResult<bool>> DeleteUserAsync(Guid actorId, Guid userId, CancellationToken ct = default)
        {
            if (actorId == Guid.Empty || userId == Guid.Empty)
                return ServiceResult<bool>.Fail(ServiceError.BadRequest);

            // Нельзя удалить самого себя.
            if (actorId == userId)
                return ServiceResult<bool>.Fail(ServiceError.Conflict);

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return ServiceResult<bool>.Fail(ServiceError.NotFound);

            var deleteResult = await _userManager.DeleteAsync(user);
            return deleteResult.Succeeded
                ? ServiceResult<bool>.Ok(true)
                : ServiceResult<bool>.Fail(ServiceError.Conflict);
        }

        private static AdminUserDto MapToDto(User user, IEnumerable<string> roles)
        {
            return new AdminUserDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                FullName = user.FullName,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl,
                RegisteredAt = user.RegisteredAt,
                Roles = roles.ToList()
            };
        }
    }
}
