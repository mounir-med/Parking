using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingSlots
{
    public class ParkingSlotsModel : PageModel
    {
        public List<ParkingSlotInfo> ListParkingSlots = new List<ParkingSlotInfo>();
        public string SuccessMessage = "";
        public string ErrorMessage = "";

        // Statistiques
        public int TotalSlots = 0;
        public int FreeSlots = 0;
        public int OccupiedSlots = 0;
        public int OccupancyRate = 0;

        private readonly IConfiguration _configuration;

        public ParkingSlotsModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = "SELECT SlotId, SlotNumber, IsOccupied FROM ParkingSlots ORDER BY SlotNumber";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ParkingSlotInfo slot = new ParkingSlotInfo
                                {
                                    SlotId = reader.GetInt32(0),
                                    SlotNumber = reader.GetString(1),
                                    IsOccupied = reader.GetBoolean(2),
                                    Status = reader.GetBoolean(2) ? "Occupé" : "Libre"
                                };
                                ListParkingSlots.Add(slot);
                            }
                        }
                    }
                }

                // Calculer les statistiques
                TotalSlots = ListParkingSlots.Count;
                FreeSlots = ListParkingSlots.Count(s => !s.IsOccupied);
                OccupiedSlots = ListParkingSlots.Count(s => s.IsOccupied);
                OccupancyRate = TotalSlots > 0 ? (OccupiedSlots * 100) / TotalSlots : 0;
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des places: " + ex.Message;
            }
        }
    }
}
