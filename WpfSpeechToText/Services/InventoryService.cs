using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using WpfSpeechToText.Models;

namespace WpfSpeechToText.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly string _filePath;
    public ObservableCollection<Car> Cars { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public InventoryService()
        : this(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "car_inventory.json"))
    {
    }

    public InventoryService(string filePath)
    {
        _filePath = filePath;
        Load();
    }

    public void Load()
    {
        Cars.Clear();

        if (File.Exists(_filePath))
        {
            var json = File.ReadAllText(_filePath);
            var cars = JsonSerializer.Deserialize<List<Car>>(json, JsonOptions);
            if (cars != null)
            {
                foreach (var car in cars)
                    Cars.Add(car);
                return;
            }
        }

        SeedDefaultCars();
        Save();
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(Cars.ToList(), JsonOptions);
        File.WriteAllText(_filePath, json);
    }

    public void Add(Car car)
    {
        Cars.Add(car);
        Save();
    }

    public bool Remove(string vin)
    {
        var car = Find(vin);
        if (car == null) return false;

        Cars.Remove(car);
        Save();
        return true;
    }

    public bool Update(string vin, Car updatedCar)
    {
        var existing = Find(vin);
        if (existing == null) return false;

        var index = Cars.IndexOf(existing);
        Cars[index] = updatedCar;
        Save();
        return true;
    }

    public Car? Find(string vin)
    {
        return Cars.FirstOrDefault(c => c.Vin.Equals(vin, StringComparison.OrdinalIgnoreCase));
    }

    private void SeedDefaultCars()
    {
        Cars.Add(new Car { Vin = "VIN-ABC12345", Make = "Toyota", Model = "Camry", Year = 2023, Color = "White", Price = 28999, Mileage = 15000 });
        Cars.Add(new Car { Vin = "VIN-DEF67890", Make = "Honda", Model = "Civic", Year = 2022, Color = "Blue", Price = 24500, Mileage = 22000 });
        Cars.Add(new Car { Vin = "VIN-GHI11223", Make = "Ford", Model = "Mustang", Year = 2024, Color = "Red", Price = 45000, Mileage = 5000 });
        Cars.Add(new Car { Vin = "VIN-JKL44556", Make = "BMW", Model = "X5", Year = 2023, Color = "Black", Price = 62000, Mileage = 12000 });
        Cars.Add(new Car { Vin = "VIN-MNO77889", Make = "Tesla", Model = "Model 3", Year = 2024, Color = "Silver", Price = 42000, Mileage = 3000 });
    }
}
