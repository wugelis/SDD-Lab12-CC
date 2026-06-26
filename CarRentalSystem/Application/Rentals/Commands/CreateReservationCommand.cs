namespace CarRentalSystem.Application.Rentals.Commands;

public class CreateReservationCommand
{
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}
