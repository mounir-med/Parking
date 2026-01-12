namespace ParkingManagmentSystem.Models
{
    public class ParkingSlotInfo
    {
        public int SlotId { get; set; }
        public string SlotNumber { get; set; }
        public bool IsOccupied { get; set; }
        public string Status { get; set; } // Pour afficher "Libre" ou "Occupé"
    }
}