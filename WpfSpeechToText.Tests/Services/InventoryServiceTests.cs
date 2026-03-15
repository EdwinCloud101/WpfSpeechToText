using System.IO;
using WpfSpeechToText.Models;
using WpfSpeechToText.Services;
using Xunit;

namespace WpfSpeechToText.Tests.Services;

public class InventoryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _filePath;

    public InventoryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CarDealershipTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _filePath = Path.Combine(_tempDir, "test_inventory.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public void Constructor_SeedsDefaultCars_WhenNoFileExists()
    {
        var service = new InventoryService(_filePath);

        Assert.Equal(5, service.Cars.Count);
        Assert.True(File.Exists(_filePath));
    }

    [Fact]
    public void Load_RestoresCarsFromFile()
    {
        // Create and save
        var service1 = new InventoryService(_filePath);
        Assert.Equal(5, service1.Cars.Count);

        // Load from same file
        var service2 = new InventoryService(_filePath);
        Assert.Equal(5, service2.Cars.Count);
        Assert.Equal("Toyota", service2.Cars[0].Make);
    }

    [Fact]
    public void Add_PersistsCar()
    {
        var service = new InventoryService(_filePath);
        var car = new Car { Vin = "VIN-NEW", Make = "Audi", Model = "A4", Year = 2025, Color = "Gray", Price = 45000, Mileage = 0 };

        service.Add(car);

        Assert.Equal(6, service.Cars.Count);

        // Verify persistence
        var service2 = new InventoryService(_filePath);
        Assert.Equal(6, service2.Cars.Count);
        Assert.Equal("Audi", service2.Cars[5].Make);
    }

    [Fact]
    public void Remove_DeletesCarByVin()
    {
        var service = new InventoryService(_filePath);
        var originalCount = service.Cars.Count;

        var result = service.Remove("VIN-ABC12345");

        Assert.True(result);
        Assert.Equal(originalCount - 1, service.Cars.Count);
        Assert.Null(service.Find("VIN-ABC12345"));
    }

    [Fact]
    public void Remove_ReturnsFalse_WhenVinNotFound()
    {
        var service = new InventoryService(_filePath);

        var result = service.Remove("VIN-NONEXISTENT");

        Assert.False(result);
    }

    [Fact]
    public void Update_ModifiesExistingCar()
    {
        var service = new InventoryService(_filePath);
        var updatedCar = new Car { Vin = "VIN-ABC12345", Make = "Toyota", Model = "Camry", Year = 2023, Color = "Blue", Price = 26000, Mileage = 18000 };

        var result = service.Update("VIN-ABC12345", updatedCar);

        Assert.True(result);
        var found = service.Find("VIN-ABC12345");
        Assert.NotNull(found);
        Assert.Equal("Blue", found!.Color);
        Assert.Equal(26000, found.Price);
    }

    [Fact]
    public void Update_ReturnsFalse_WhenVinNotFound()
    {
        var service = new InventoryService(_filePath);
        var car = new Car { Vin = "VIN-NOPE", Make = "X" };

        var result = service.Update("VIN-NOPE", car);

        Assert.False(result);
    }

    [Fact]
    public void Find_ReturnsCar_CaseInsensitive()
    {
        var service = new InventoryService(_filePath);

        var car = service.Find("vin-abc12345");

        Assert.NotNull(car);
        Assert.Equal("Toyota", car!.Make);
    }

    [Fact]
    public void Find_ReturnsNull_WhenNotFound()
    {
        var service = new InventoryService(_filePath);

        var car = service.Find("VIN-NONEXISTENT");

        Assert.Null(car);
    }
}
