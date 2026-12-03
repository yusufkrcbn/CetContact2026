using CetContact.Models;
using SQLite;
using System.Diagnostics;
using ContactPhone = CetContact.Models.ContactPhone;

namespace CetContact.Data;

public class CetContactDatabase
{
    private SQLiteConnection? db;

    private SQLiteConnection CreateDatabase()
    {
        var path = Path.Combine(
            FileSystem.AppDataDirectory, "contacts.db3");

        var connection = new SQLiteConnection(path);

        try
        {
            connection.CreateTable<PhoneContact>();
            connection.CreateTable<ContactPhone>();

            connection.RunInTransaction(() =>
            {
                foreach (var contact in connection.Table<PhoneContact>().ToList())
                {
                    if (string.IsNullOrWhiteSpace(contact.PhoneNumber))
                        continue;

                    var count = connection.Table<ContactPhone>()
                        .Where(p => p.ContactId == contact.Id)
                        .Count();

                    if (count == 0)
                    {
                        connection.Insert(new ContactPhone
                        {
                            ContactId = contact.Id,
                            Number = contact.PhoneNumber
                        });
                    }

                    contact.PhoneNumber = null;
                    connection.Update(contact);
                }
            });

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private T Execute<T>(Func<SQLiteConnection, T> operation)
    {
        try
        {
            db ??= CreateDatabase();
            return operation(db);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);
            throw;
        }
    }

    public List<PhoneContact> GetAll()
    {
        return Execute(connection =>
        {
            var contacts = connection.Table<PhoneContact>()
                .OrderBy(p => p.Name)
                .ToList();

            var phones = connection.Table<ContactPhone>()
                .OrderBy(p => p.Id)
                .ToList()
                .ToLookup(p => p.ContactId);

            foreach (var contact in contacts)
            {
                contact.PhoneNumbers = phones[contact.Id]
                    .Select(p => p.Number)
                    .ToList();
            }

            return contacts;
        });
    }

    public void AddContact(PhoneContact contact)
    {
        Execute(connection =>
        {
            connection.RunInTransaction(() =>
            {
                connection.Insert(contact);

                foreach (var number in contact.PhoneNumbers)
                {
                    connection.Insert(new ContactPhone
                    {
                        ContactId = contact.Id,
                        Number = number
                    });
                }
            });

            return 0;
        });
    }

    public void Update(PhoneContact contact)
    {
        Execute(connection =>
        {
            connection.RunInTransaction(() =>
            {
                if (connection.Update(contact) == 0)
                    throw new InvalidOperationException("Contact not found.");

                connection.Execute(
                    "DELETE FROM ContactPhone WHERE ContactId = ?",
                    contact.Id);

                foreach (var number in contact.PhoneNumbers)
                {
                    connection.Insert(new ContactPhone
                    {
                        ContactId = contact.Id,
                        Number = number
                    });
                }
            });

            return 0;
        });
    }

    public void Delete(int id)
    {
        Execute(connection =>
        {
            connection.RunInTransaction(() =>
            {
                connection.Execute(
                    "DELETE FROM ContactPhone WHERE ContactId = ?", id);

                if (connection.Delete<PhoneContact>(id) == 0)
                    throw new InvalidOperationException("Contact not found.");
            });

            return 0;
        });
    }
}
