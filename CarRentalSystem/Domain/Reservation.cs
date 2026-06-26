namespace CarRentalSystem.Domain;

public class Reservation
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalFee { get; set; }
    public DateTime CreatedAt { get; set; }
}
