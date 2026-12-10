using System.ComponentModel.DataAnnotations;

using Bplaboral.Domain.Identity;

namespace Bplaboral.Web.Models;

public sealed class CreateUserRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Customer;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public sealed class UpdateUserRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Customer;

    public UserStatus Status { get; set; } = UserStatus.Active;

    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }
}