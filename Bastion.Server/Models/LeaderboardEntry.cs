namespace Bastion.Server.Models;

public class LeaderboardEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string BoardId { get; set; } = string.Empty;
    public long Score { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
