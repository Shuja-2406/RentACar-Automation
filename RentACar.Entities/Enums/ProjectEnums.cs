namespace RentACar.Entities.Enums
{
    public enum UserRole
    {
        Admin = 1,
        Employee = 2
    }

    public enum VehicleStatus
    {
        Available = 1,
        Rented = 2,
        Reserved = 3,
        Maintenance = 4
    }

    public enum FuelType
    {
        Gasoline = 1,
        Diesel = 2,
        Hybrid = 3,
        Electric = 4
    }

    public enum TransmissionType
    {
        Manual = 1,
        Automatic = 2
    }

    public enum ReservationStatus
    {
        Pending = 1,
        Confirmed = 2,
        Cancelled = 3,
        Converted = 4
    }

    public enum RentalStatus
    {
        Active = 1,
        Completed = 2,
        Overdue = 3
    }

    public enum PaymentMethod
    {
        Cash = 1,
        Card = 2,
        BankTransfer = 3
    }

    public enum PaymentType
    {
        Deposit = 1,
        Rental = 2,
        Penalty = 3,
        Refund = 4
    }

    public enum CustomerType
    {
        Individual = 1,
        Corporate = 2
    }
}
