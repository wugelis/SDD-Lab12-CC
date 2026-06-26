using System.Collections.Concurrent;
using CarRentalSystem.Application.Rentals;
using CarRentalSystem.Domain;

namespace CarRentalSystem.Infrastructure.Repositories;

public sealed class InMemoryReservationRepository : IReservationRepository
{
    private readonly ConcurrentDictionary<int, Reservation> _store = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public Task<bool> HasConflictAsync(int vehicleId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
    {
        lock (_lock)
        {
            var conflict = _store.Values.Any(r =>
                r.VehicleId == vehicleId &&
                r.StartDate < endDate &&
                r.EndDate > startDate);
            return Task.FromResult(conflict);
        }
    }

    public Task AddAsync(Reservation reservation, CancellationToken ct = default)
    {
        lock (_lock)
        {
            reservation.Id = _nextId++;
            reservation.CreatedAt = DateTime.UtcNow;
            _store[reservation.Id] = reservation;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Reservation>> GetByCustomerIdAsync(int customerId, CancellationToken ct = default)
    {
        IReadOnlyList<Reservation> result = _store.Values
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
        return Task.FromResult(result);
    }
}
