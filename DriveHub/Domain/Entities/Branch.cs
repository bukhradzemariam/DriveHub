
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

public class Branch : BaseEntity
{
    public string Name { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    public ICollection<Car> Cars { get; private set; }
        = new List<Car>();

    private Branch() { }

    private Branch(
        string name,
        string address,
        string city,
        string phone)
    {
        Name = name.Trim();
        Address = address.Trim();
        City = city.Trim();
        Phone = phone.Trim();
    }

    

    private static void ValidateBranchData(
        string name,
        string address,
        string city,
        string phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Branch name is required.");

        if (name.Trim().Length < 2 ||
            name.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Branch name must contain between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Branch address is required.");

        if (address.Trim().Length > 200)
            throw new ArgumentException(
                "Address cannot exceed 200 characters.");

        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("Branch city is required.");

        if (city.Trim().Length > 100)
            throw new ArgumentException(
                "City cannot exceed 100 characters.");

        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Branch phone is required.");

        if (phone.Trim().Length > 30)
            throw new ArgumentException(
                "Phone cannot exceed 30 characters.");
    }

    

    public static Branch Create(
        string name,
        string address,
        string city,
        string phone)
    {
        ValidateBranchData(name, address, city, phone);

        return new Branch(
            name,
            address,
            city,
            phone);
    }


    public void UpdateDetails(
        string name,
        string address,
        string city,
        string phone)
    {
        ValidateBranchData(name, address, city, phone);

        Name = name.Trim();
        Address = address.Trim();
        City = city.Trim();
        Phone = phone.Trim();

        MarkAsUpdated();
    }
}
