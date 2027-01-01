
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class CarCategoryService
{
    public void CreateCategory(string name, string description)
    {
        if (!Auth.IsAdmin())
            throw new UnauthorizedAccessException(
                "Only admins can manage categories.");

        using var db = new Database();

        var category = CarCategory.Create(name, description);

        bool categoryExists = db.CarCategories.Any(existing =>
            existing.Name.ToLower() == category.Name.ToLower());

        if (categoryExists)
            throw new InvalidOperationException(
                "This category already exists.");

        db.CarCategories.Add(category);
        db.SaveChanges();
    }

    public List<CarCategory> GetAllCategories()
    {
        using var db = new Database();

        return db.CarCategories
            .AsNoTracking()
            .Include(category => category.Cars)
            .OrderBy(category => category.Name)
            .ToList();
    }

    public CarCategory? GetCategoryById(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid category ID.");

        using var db = new Database();

        return db.CarCategories
            .AsNoTracking()
            .Include(category => category.Cars)
            .FirstOrDefault(category => category.Id == id);
    }

    public void UpdateCategory(
        int id,
        string name,
        string description)
    {
        if (!Auth.IsAdmin())
            throw new UnauthorizedAccessException(
                "Only admins can manage categories.");

        if (id <= 0)
            throw new ArgumentException("Invalid category ID.");

        using var db = new Database();

        var category = db.CarCategories
            .FirstOrDefault(category => category.Id == id);

        if (category == null)
            throw new InvalidOperationException(
                "Category was not found.");

        var temporaryCategory = CarCategory.Create(
            name,
            description);

        bool nameExists = db.CarCategories.Any(existing =>
            existing.Id != id &&
            existing.Name.ToLower() ==
            temporaryCategory.Name.ToLower());

        if (nameExists)
            throw new InvalidOperationException(
                "Another category already uses this name.");

        category.UpdateDetails(name, description);

        db.SaveChanges();
    }

    public void DeleteCategory(int id)
    {
        if (!Auth.IsAdmin())
            throw new UnauthorizedAccessException(
                "Only admins can manage categories.");

        if (id <= 0)
            throw new ArgumentException("Invalid category ID.");

        using var db = new Database();

        var category = db.CarCategories
            .FirstOrDefault(category => category.Id == id);

        if (category == null)
            throw new InvalidOperationException(
                "Category was not found.");

        bool hasCars = db.Cars
            .Any(car => car.CarCategoryId == id);

        if (hasCars)
            throw new InvalidOperationException(
                "Cannot delete a category that has cars.");

        db.CarCategories.Remove(category);
        db.SaveChanges();
    }

    public List<CarCategory> SearchCategories(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetAllCategories();

        searchTerm = searchTerm.Trim();

        using var db = new Database();

        return db.CarCategories
            .AsNoTracking()
            .Where(category =>
                category.Name.Contains(searchTerm) ||
                (category.Description != null &&
                 category.Description.Contains(searchTerm)))
            .OrderBy(category => category.Name)
            .ToList();
    }

    public int CountCategories()
    {
        using var db = new Database();

        return db.CarCategories.Count();
    }
}
