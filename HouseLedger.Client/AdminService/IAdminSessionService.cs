using HouseLedger.Shared.DTO.User;
using HouseLedger.Shared.Response;

namespace HouseLedger.Client.AdminService;

public interface IAdminSessionService
{
    Task<ServiceResponse<IReadOnlyList<ActiveSessionDto>>> GetActiveSessionsAsync(string? search);
    Task<ServiceResponse<bool>> EndSessionAsync(Guid sessionId);
}
