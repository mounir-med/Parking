namespace ParkingManagmentSystem.Models
{
    public class VehicleInfo
    {
        public int VehicleId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public int OwnerId { get; set; }
        public string OwnerName { get; set; } // Pour afficher le nom du propriétaire
    }
}