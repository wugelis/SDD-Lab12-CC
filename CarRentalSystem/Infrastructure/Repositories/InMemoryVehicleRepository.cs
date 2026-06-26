using CarRentalSystem.Application.Rentals;
using CarRentalSystem.Domain;

namespace CarRentalSystem.Infrastructure.Repositories;

public sealed class InMemoryVehicleRepository : IVehicleRepository
{
    private readonly IReadOnlyList<Vehicle> _vehicles =
    [
        new Vehicle { Id = 1, Name = "Toyota Corolla", Category = "轎車", DailyRate = 1500.00m },
        new Vehicle { Id = 2, Name = "Toyota RAV4",    Category = "SUV",  DailyRate = 2200.00m },
        new Vehicle { Id = 3, Name = "Ford Transit",   Category = "廂型車", DailyRate = 2800.00m }
    ];

    public Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult(_vehicles);

    public Task<Vehicle?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var vehicle = _vehicles.FirstOrDefault(v => v.Id == id);
        return Task.FromResult(vehicle);
    }
}
