namespace HouseLedger.Shared.DTO.User
{
    public class ActiveSessionDto
    {
        public Guid SessionId { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? DisplayName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime LastActivityAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }
}
