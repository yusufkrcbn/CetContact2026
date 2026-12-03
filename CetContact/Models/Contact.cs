namespace CetContact.Models;
using SQLite;

[Table("Contact")]
public class PhoneContact
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(100)]
    public string? Name { get; set; }

    [MaxLength(100)]
    public string? PhoneNumber { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [Ignore]
    public List<string> PhoneNumbers { get; set; } = new();

    [Ignore]
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.TrimStart()[0].ToString().ToUpper();

    [Ignore]
    public string PhoneDisplay => string.Join("\n", PhoneNumbers);
}