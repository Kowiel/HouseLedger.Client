using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HouseLedger.Server.StaticClasses;
using HouseLedger.Shared.DTO.Auth;
using HouseLedger.Shared.DTO.Contact;
using HouseLedger.Shared.DTO.Room;
using HouseLedger.Shared.DTO.Tool;
using HouseLedger.Shared.DTO.User;

namespace HouseLedger.Tests;

// Each test creates its own mock user and removes it afterwards, even if the test fails.
public class EndpointTests : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private const string Password = "Example123!";

    private readonly HttpClient _client;
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..10];
    private bool _userCreated;

    public EndpointTests(ApiFixture fixture) => _client = fixture.CreateClient();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_userCreated)
        {
            (await _client.DeleteAsync($"{ApiRoutes.UserCRUD}/me")).Dispose();
        }
        _client.Dispose();
    }

    [Fact]
    public async Task Create_Assign_Lend_And_Return_Tool()
    {
        await CreateUserAndLoginAsync();

        var room = await PostAsync<RoomDto>(ApiRoutes.Rooms, new RoomRequest { Name = $"Room {_suffix}" });
        var tool = await PostAsync<ToolDto>(ApiRoutes.Tools, new ToolRequest { Name = $"Drill {_suffix}" });
        var contact = await PostAsync<ContactDto>(ApiRoutes.Contacts, new ContactRequest { DisplayName = $"Alex {_suffix}" });

        var request = new ToolRequest { Name = tool.Name, RoomId = room.Id };
        Assert.Equal(room.Id, (await PutToolAsync(tool.Id, request)).RoomId);

        request.LentToContactId = contact.Id;
        request.LentAt = DateTime.UtcNow;
        Assert.Equal(contact.Id, (await PutToolAsync(tool.Id, request)).LentToContactId);

        using var returned = await _client.PostAsync($"{ApiRoutes.Tools}/{tool.Id}/return", null);
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        var returnedTool = await returned.Content.ReadFromJsonAsync<ToolDto>();
        Assert.Null(returnedTool!.LentToContactId);
        Assert.Equal(room.Id, returnedTool.RoomId);
    }

    [Fact]
    public async Task Delete_Tool_Contact_Room_And_User()
    {
        await CreateUserAndLoginAsync();

        var room = await PostAsync<RoomDto>(ApiRoutes.Rooms, new RoomRequest { Name = $"Room {_suffix}" });
        var contact = await PostAsync<ContactDto>(ApiRoutes.Contacts, new ContactRequest { DisplayName = $"Alex {_suffix}" });
        var tool = await PostAsync<ToolDto>(ApiRoutes.Tools, new ToolRequest { Name = $"Drill {_suffix}", RoomId = room.Id });

        await AssertDeletedAsync($"{ApiRoutes.Tools}/{tool.Id}");
        await AssertDeletedAsync($"{ApiRoutes.Contacts}/{contact.Id}");
        await AssertDeletedAsync($"{ApiRoutes.Rooms}/{room.Id}");

        using var deleteUser = await _client.DeleteAsync($"{ApiRoutes.UserCRUD}/me");
        Assert.Equal(HttpStatusCode.OK, deleteUser.StatusCode);
        _userCreated = false;
    }

    private async Task CreateUserAndLoginAsync()
    {
        var email = $"test-{_suffix}@example.com";
        using var create = await _client.PostAsJsonAsync($"{ApiRoutes.UserCRUD}/createuser", new CreateUserRequest
        {
            UserName = $"test{_suffix}",
            Email = email,
            Password = Password,
            RetypePassword = Password,
            FirstName = "Test",
            LastName = "User"
        });
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        _userCreated = true;

        using var login = await _client.PostAsJsonAsync($"{ApiRoutes.Autorization}/login",
            new LoginRequest { Email = email, Password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
    }

    private async Task<T> PostAsync<T>(string route, object body)
    {
        using var response = await _client.PostAsJsonAsync(route, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<ToolDto> PutToolAsync(Guid id, ToolRequest body)
    {
        using var response = await _client.PutAsJsonAsync($"{ApiRoutes.Tools}/{id}", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ToolDto>())!;
    }

    private async Task AssertDeletedAsync(string route)
    {
        using var delete = await _client.DeleteAsync(route);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var get = await _client.GetAsync(route);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}
