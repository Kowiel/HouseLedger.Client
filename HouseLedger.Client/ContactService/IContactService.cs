using HouseLedger.Shared.DTO.Contact;
using HouseLedger.Shared.Models;
using HouseLedger.Shared.Response;

namespace HouseLedger.Client.ContactService;

public interface IContactService
{
    Task<ServiceResponse<IReadOnlyList<Contact>>> GetAllAsync();
    Task<ServiceResponse<Contact?>> GetByIdAsync(Guid id);
    Task<ServiceResponse<Contact?>> CreateAsync(ContactRequest request);
    Task<ServiceResponse<Contact?>> UpdateAsync(Guid id, ContactRequest request);
    Task<ServiceResponse<bool>> DeleteAsync(Guid id);
}
