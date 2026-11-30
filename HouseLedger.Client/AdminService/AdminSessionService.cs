using System.Net.Http.Json;
using HouseLedger.Shared.DTO.User;
using HouseLedger.Shared.Response;

namespace HouseLedger.Client.AdminService;

public sealed class AdminSessionService : IAdminSessionService
{
    private const string SessionsEndpoint = "api/v1/admin/sessions";
    private readonly HttpClient _httpClient;

    public AdminSessionService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ServiceResponse<IReadOnlyList<ActiveSessionDto>>> GetActiveSessionsAsync(string? search)
    {
        var endpoint = string.IsNullOrWhiteSpace(search)
            ? SessionsEndpoint
            : $"{SessionsEndpoint}?search={Uri.EscapeDataString(search.Trim())}";

        using var response = await _httpClient.GetAsync(endpoint);
        if (!response.IsSuccessStatusCode)
        {
            return new ServiceResponse<IReadOnlyList<ActiveSessionDto>>
            {
                Data = [],
                Success = false,
                Message = await ReadErrorMessageAsync(response, "Active sessions could not be loaded.")
            };
        }

        return new ServiceResponse<IReadOnlyList<ActiveSessionDto>>
        {
            Data = await response.Content.ReadFromJsonAsync<List<ActiveSessionDto>>() ?? [],
            Success = true,
            Message = "Active sessions loaded."
        };
    }

    public async Task<ServiceResponse<bool>> EndSessionAsync(Guid sessionId)
    {
        using var response = await _httpClient.DeleteAsync($"{SessionsEndpoint}/{sessionId}");
        if (!response.IsSuccessStatusCode)
        {
            return new ServiceResponse<bool>
            {
                Data = false,
                Success = false,
                Message = await ReadErrorMessageAsync(response, "The session could not be ended.")
            };
        }

        return new ServiceResponse<bool>
        {
            Data = true,
            Success = true,
            Message = "Session ended. The user must sign in again."
        };
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, string fallback)
    {
        var message = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(message) ? fallback : message.Trim('"');
    }
}
