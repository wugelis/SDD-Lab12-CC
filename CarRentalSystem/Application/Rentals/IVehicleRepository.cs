using CarRentalSystem.Domain;

namespace CarRentalSystem.Application.Rentals;

public interface IVehicleRepository
{
    Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken ct = default);
    Task<Vehicle?> GetByIdAsync(int id, CancellationToken ct = default);
}
