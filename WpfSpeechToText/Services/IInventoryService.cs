using System.Collections.ObjectModel;
using WpfSpeechToText.Models;

namespace WpfSpeechToText.Services;

public interface IInventoryService
{
    ObservableCollection<Car> Cars { get; }
    void Load();
    void Save();
    void Add(Car car);
    bool Remove(string vin);
    bool Update(string vin, Car updatedCar);
    Car? Find(string vin);
}
