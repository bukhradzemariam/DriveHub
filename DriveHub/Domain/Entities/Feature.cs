
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

public class Feature : BaseEntity
{
    public string Name { get; private set; } = string.Empty;

    public ICollection<Car> Cars { get; private set; }
        = new List<Car>();

    private Feature() { }

    private Feature(string name)
    {
        Name = name.Trim();
    }


    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                "Feature name is required.");

        if (name.Trim().Length < 2 ||
            name.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Feature name must contain between 2 and 100 characters.");
        }
    }


    public static Feature Create(string name)
    {
        ValidateName(name);

        return new Feature(name);
    }


    public void UpdateName(string name)
    {
        ValidateName(name);

        Name = name.Trim();

        MarkAsUpdated();
    }
}
