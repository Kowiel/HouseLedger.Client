using System.Net.Http.Json;
using HouseLedger.Shared.DTO.Contact;
using HouseLedger.Shared.Models;
using HouseLedger.Shared.Response;

namespace HouseLedger.Client.ContactService;

public sealed class ContactService : IContactService
{
    private const string ContactsEndpoint = "api/v1/contacts";
    private readonly HttpClient _httpClient;

    public ContactService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ServiceResponse<IReadOnlyList<Contact>>> GetAllAsync()
    {
        using var response = await _httpClient.GetAsync(ContactsEndpoint);
        if (!response.IsSuccessStatusCode)
        {
            return Failure<IReadOnlyList<Contact>>(await ReadErrorMessageAsync(response, "Contacts could not be loaded."));
        }

        var contacts = await response.Content.ReadFromJsonAsync<List<ContactDto>>() ?? [];
        return new ServiceResponse<IReadOnlyList<Contact>>
        {
            Data = contacts.Select(MapContact).ToList(),
            Success = true,
            Message = "Contacts loaded successfully."
        };
    }

    public async Task<ServiceResponse<Contact?>> GetByIdAsync(Guid id)
    {
        using var response = await _httpClient.GetAsync($"{ContactsEndpoint}/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return Failure<Contact?>(await ReadErrorMessageAsync(response, "Contact could not be loaded."));
        }

        var contact = await response.Content.ReadFromJsonAsync<ContactDto>();
        return contact is null
            ? Failure<Contact?>("Contact could not be loaded.")
            : new ServiceResponse<Contact?>
            {
                Data = MapContact(contact),
                Success = true,
                Message = "Contact loaded successfully."
            };
    }

    public Task<ServiceResponse<Contact?>> CreateAsync(ContactRequest request) =>
        SaveAsync(_httpClient.PostAsJsonAsync(ContactsEndpoint, request), "Contact created successfully.", "Contact creation failed.");

    public Task<ServiceResponse<Contact?>> UpdateAsync(Guid id, ContactRequest request) =>
        SaveAsync(_httpClient.PutAsJsonAsync($"{ContactsEndpoint}/{id}", request), "Contact updated successfully.", "Contact update failed.");

    public async Task<ServiceResponse<bool>> DeleteAsync(Guid id)
    {
        using var response = await _httpClient.DeleteAsync($"{ContactsEndpoint}/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return Failure<bool>(await ReadErrorMessageAsync(response, "Contact deletion failed."), false);
        }

        return new ServiceResponse<bool>
        {
            Data = true,
            Success = true,
            Message = "Contact deleted successfully."
        };
    }

    private async Task<ServiceResponse<Contact?>> SaveAsync(
        Task<HttpResponseMessage> responseTask,
        string successMessage,
        string failureMessage)
    {
        using var response = await responseTask;
        if (!response.IsSuccessStatusCode)
        {
            return Failure<Contact?>(await ReadErrorMessageAsync(response, failureMessage));
        }

        var contact = await response.Content.ReadFromJsonAsync<ContactDto>();
        return contact is null
            ? Failure<Contact?>(failureMessage)
            : new ServiceResponse<Contact?>
            {
                Data = MapContact(contact),
                Success = true,
                Message = successMessage
            };
    }

    private static Contact MapContact(ContactDto dto) => new()
    {
        Id = dto.Id,
        DisplayName = dto.DisplayName,
        PhoneNumber = dto.PhoneNumber,
        Email = dto.Email,
        Notes = dto.Notes,
        CreatedAt = dto.CreatedAt
    };

    private static ServiceResponse<T> Failure<T>(string message, T data = default!) => new()
    {
        Data = data,
        Success = false,
        Message = message
    };

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, string fallback)
    {
        var message = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(message) ? fallback : message.Trim('"');
    }
}
