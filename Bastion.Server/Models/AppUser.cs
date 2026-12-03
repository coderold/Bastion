using System;

namespace Bastion.Server.Models;

public class AppUser
{
    public Guid Id { get; set; } = new Guid();
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public string? DeviceId { get; set; }
    public string DisplayName { get; set; } = "Player";
    public bool IsGuest { get; set; }
    public DateTime CreatedAt { get; set; }
}