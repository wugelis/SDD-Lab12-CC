using CarRentalSystem.Domain;

namespace CarRentalSystem.Application.Rentals;

public interface IReservationRepository
{
    Task<bool> HasConflictAsync(int vehicleId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);
    Task AddAsync(Reservation reservation, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> GetByCustomerIdAsync(int customerId, CancellationToken ct = default);
}
