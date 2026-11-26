using System.Text.Json;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.Procurement;

/// <summary>A supplier of the factory. Name is unique; rating 1 to 5.</summary>
public sealed class Supplier : AuditableEntity, ICustomizable
{
    public const int NameMaxLength = 150;
    public const int CategoryMaxLength = 100;
    public const int ContactPersonMaxLength = 150;
    public const int PhoneMaxLength = 50;
    public const int EmailMaxLength = 200;
    public const int CityMaxLength = 100;

    private Supplier() { }

    private Supplier(Guid id) : base(id) { }

    /// <summary>Custom field values keyed by definition id (spec 08).</summary>
    public IReadOnlyDictionary<string, JsonElement> CustomFields { get; private set; } = CustomFieldValues.None;

    public void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values) => CustomFields = values;

    public string Name { get; private set; } = string.Empty;

    public string Category { get; private set; } = string.Empty;

    public int Rating { get; private set; }

    public string ContactPerson { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static Supplier Create(
        string name, string category, int rating, string contactPerson, string phone, string email, string city, Guid? id = null)
    {
        var supplier = id is { } fixedId ? new Supplier(fixedId) : new Supplier();
        supplier.Update(name, category, rating, contactPerson, phone, email, city);
        return supplier;
    }

    public void Update(string name, string category, int rating, string contactPerson, string phone, string email, string city)
    {
        if (rating is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        }

        Name = name.Trim();
        Category = category.Trim();
        Rating = rating;
        ContactPerson = contactPerson.Trim();
        Phone = phone.Trim();
        Email = email.Trim();
        City = city.Trim();
    }
}
