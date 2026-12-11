namespace Pharmacy.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    /// <summary>Pharmacist, Manager or Technician.</summary>
    public string Role { get; set; } = Roles.Pharmacist;
}

public static class Roles
{
    public const string Pharmacist = "Pharmacist";
    public const string Manager = "Manager";
}
