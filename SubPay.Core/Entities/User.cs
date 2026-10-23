

using System.ComponentModel.DataAnnotations;

namespace SubPay.Core.Entities;

public class User
{

    public static class Roles
    {
        public const string User = "User";
        public const string Admin = "Admin";
    }

    [Key]
    public Guid Id { get; set; }
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;
    [Required]
    [StringLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    [Required]
    [StringLength(255)]
    public string PasswordSalt { get; set; } = string.Empty;

    public string Role { get; set; } = "User";
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;




    public User() { }

    public User(string name, string email, string passwordHash, string passwordSalt) : this()
    {
        Id = Guid.NewGuid();
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
        CreationDate = DateTime.UtcNow;

    }

    public User(string roleName, string name, string email, string passwordHash, string passwordSalt) : this(name, email, passwordHash, passwordSalt)
    {
        Role = roleName;
    }


}
