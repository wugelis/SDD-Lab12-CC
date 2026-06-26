using CarRentalSystem.Application.Rentals.Commands;
using CarRentalSystem.Application.Rentals.Queries;
using CarRentalSystem.Domain;

namespace CarRentalSystem.Application.Rentals;

public class RentalService(IVehicleRepository vehicleRepository, IReservationRepository reservationRepository)
{
    public async Task<IReadOnlyList<Vehicle>> GetAvailableVehiclesAsync(
        GetAvailableVehiclesQuery query, CancellationToken ct = default)
        => await vehicleRepository.GetAllAsync(ct);

    public async Task<Vehicle?> GetVehicleByIdAsync(int id, CancellationToken ct = default)
        => await vehicleRepository.GetByIdAsync(id, ct);

    public decimal CalculateFee(Vehicle vehicle, DateOnly startDate, DateOnly endDate)
    {
        var days = endDate.DayNumber - startDate.DayNumber;
        return vehicle.DailyRate * days;
    }

    public async Task<Reservation> CreateReservationAsync(
        CreateReservationCommand command, CancellationToken ct = default)
    {
        if (command.EndDate <= command.StartDate)
            throw new ArgumentException("結束日期必須晚於開始日期。");

        var vehicle = await vehicleRepository.GetByIdAsync(command.VehicleId, ct)
            ?? throw new ArgumentException("找不到指定車型。");

        if (await reservationRepository.HasConflictAsync(
                command.VehicleId, command.StartDate, command.EndDate, ct))
            throw new InvalidOperationException("所選車型在此時間區間已被預約，請選擇其他時間或車型。");

        var reservation = new Reservation
        {
            CustomerId = command.CustomerId,
            VehicleId = command.VehicleId,
            StartDate = command.StartDate,
            EndDate = command.EndDate,
            TotalFee = CalculateFee(vehicle, command.StartDate, command.EndDate)
        };

        await reservationRepository.AddAsync(reservation, ct);
        return reservation;
    }

    public async Task<IReadOnlyList<Reservation>> GetHistoryAsync(
        GetReservationHistoryQuery query, CancellationToken ct = default)
        => await reservationRepository.GetByCustomerIdAsync(query.CustomerId, ct);
}
