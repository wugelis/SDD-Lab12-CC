using CarRentalSystem.Application.Rentals;
using CarRentalSystem.Application.Rentals.Commands;
using CarRentalSystem.Application.Rentals.Queries;
using CarRentalSystem.Infrastructure.Repositories;

namespace CarRentalSystem.Tests;

public class RentalServiceTests
{
    private static RentalService CreateService() =>
        new(new InMemoryVehicleRepository(), new InMemoryReservationRepository());

    [Fact]
    public async Task GetAvailableVehicles_ReturnsThreeSeedVehicles()
    {
        var service = CreateService();
        var vehicles = await service.GetAvailableVehiclesAsync(new GetAvailableVehiclesQuery());

        Assert.Equal(3, vehicles.Count);
    }

    [Fact]
    public void CalculateFee_3DaysSUV_ReturnsCorrectAmount()
    {
        var service = CreateService();
        var vehicle = new CarRentalSystem.Domain.Vehicle { DailyRate = 2200m };
        var start = new DateOnly(2026, 7, 1);
        var end = new DateOnly(2026, 7, 4);

        var fee = service.CalculateFee(vehicle, start, end);

        Assert.Equal(6600m, fee);
    }

    [Fact]
    public async Task CreateReservation_NoConflict_Succeeds()
    {
        var service = CreateService();
        var cmd = new CreateReservationCommand
        {
            CustomerId = 1, VehicleId = 1,
            StartDate = new DateOnly(2026, 8, 1),
            EndDate = new DateOnly(2026, 8, 5)
        };

        var reservation = await service.CreateReservationAsync(cmd);

        Assert.True(reservation.Id > 0);
        Assert.Equal(6000m, reservation.TotalFee); // 1500 * 4
    }

    [Fact]
    public async Task CreateReservation_TimeConflict_ThrowsInvalidOperation()
    {
        var service = CreateService();
        var cmd1 = new CreateReservationCommand
        {
            CustomerId = 1, VehicleId = 1,
            StartDate = new DateOnly(2026, 9, 1),
            EndDate = new DateOnly(2026, 9, 5)
        };
        await service.CreateReservationAsync(cmd1);

        var cmd2 = new CreateReservationCommand
        {
            CustomerId = 2, VehicleId = 1,
            StartDate = new DateOnly(2026, 9, 3),
            EndDate = new DateOnly(2026, 9, 7)
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateReservationAsync(cmd2));
    }

    [Fact]
    public async Task CreateReservation_EndBeforeStart_ThrowsArgumentException()
    {
        var service = CreateService();
        var cmd = new CreateReservationCommand
        {
            CustomerId = 1, VehicleId = 1,
            StartDate = new DateOnly(2026, 10, 5),
            EndDate = new DateOnly(2026, 10, 3)
        };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateReservationAsync(cmd));
    }

    [Fact]
    public async Task CreateReservation_EndEqualsStart_ThrowsArgumentException()
    {
        var service = CreateService();
        var cmd = new CreateReservationCommand
        {
            CustomerId = 1, VehicleId = 1,
            StartDate = new DateOnly(2026, 10, 5),
            EndDate = new DateOnly(2026, 10, 5)
        };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateReservationAsync(cmd));
    }

    [Fact]
    public async Task GetHistory_ReturnsOnlyCustomerReservations()
    {
        var service = CreateService();
        await service.CreateReservationAsync(new CreateReservationCommand
        {
            CustomerId = 1, VehicleId = 1,
            StartDate = new DateOnly(2026, 11, 1),
            EndDate = new DateOnly(2026, 11, 3)
        });
        await service.CreateReservationAsync(new CreateReservationCommand
        {
            CustomerId = 2, VehicleId = 2,
            StartDate = new DateOnly(2026, 11, 1),
            EndDate = new DateOnly(2026, 11, 3)
        });

        var history = await service.GetHistoryAsync(new GetReservationHistoryQuery { CustomerId = 1 });

        Assert.Single(history);
        Assert.All(history, r => Assert.Equal(1, r.CustomerId));
    }
}
