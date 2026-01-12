namespace ParkingManagmentSystem.Models
{
    public class ParkingRecordInfo
    {
        public int RecordId { get; set; }
        public int VehicleId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public int SlotId { get; set; }
        public string SlotNumber { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime? ExitTime { get; set; }
        public string Duration { get; set; }
        public string Status { get; set; } // "En cours" ou "Terminé"
    }
}