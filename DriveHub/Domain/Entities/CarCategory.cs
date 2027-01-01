
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

public class CarCategory : BaseEntity
{
    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public ICollection<Car> Cars { get; private set; }
        = new List<Car>();

    private CarCategory() { }

    private CarCategory(string name, string description)
    {
        Name = name.Trim();
        Description = description.Trim();
    }


    private static void ValidateCategoryData(
        string name,
        string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                "Category name is required.");

        if (name.Trim().Length < 2 ||
            name.Trim().Length > 50)
        {
            throw new ArgumentException(
                "Category name must contain between 2 and 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException(
                "Category description is required.");

        if (description.Trim().Length > 500)
            throw new ArgumentException(
                "Description cannot exceed 500 characters.");
    }


    public static CarCategory Create(
        string name,
        string description)
    {
        ValidateCategoryData(name, description);

        return new CarCategory(name, description);
    }

    

    public void UpdateDetails(
        string name,
        string description)
    {
        ValidateCategoryData(name, description);

        Name = name.Trim();
        Description = description.Trim();

        MarkAsUpdated();
    }
}
