namespace CetContact.Models;
using SQLite;

[Table("ContactPhone")]
public class ContactPhone
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ContactId { get; set; }

    [MaxLength(100)]
    public string Number { get; set; } = "";
}