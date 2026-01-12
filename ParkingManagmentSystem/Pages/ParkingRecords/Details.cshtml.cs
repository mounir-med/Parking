using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingRecords
{
    public class DetailsModel : PageModel
    {
        public ParkingRecordInfo ParkingRecordInfo = new ParkingRecordInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public DetailsModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            string id = Request.Query["id"];

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = @"
                        SELECT pr.RecordId, pr.VehicleId, v.LicensePlate, v.VehicleType, 
                               pr.SlotId, ps.SlotNumber, pr.EntryTime, pr.ExitTime
                        FROM ParkingRecords pr
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE pr.RecordId = @id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                ParkingRecordInfo.RecordId = reader.GetInt32(0);
                                ParkingRecordInfo.VehicleId = reader.GetInt32(1);
                                ParkingRecordInfo.LicensePlate = reader.GetString(2);
                                ParkingRecordInfo.VehicleType = reader.GetString(3);
                                ParkingRecordInfo.SlotId = reader.GetInt32(4);
                                ParkingRecordInfo.SlotNumber = reader.GetString(5);
                                ParkingRecordInfo.EntryTime = reader.GetDateTime(6);
                                ParkingRecordInfo.ExitTime = reader.IsDBNull(7) ? null : reader.GetDateTime(7);

                                // Définir le statut
                                ParkingRecordInfo.Status = ParkingRecordInfo.ExitTime.HasValue ? "Terminé" : "En cours";

                                // Calculer la durée
                                TimeSpan duration;
                                if (ParkingRecordInfo.ExitTime.HasValue)
                                {
                                    duration = ParkingRecordInfo.ExitTime.Value - ParkingRecordInfo.EntryTime;
                                }
                                else
                                {
                                    duration = DateTime.Now - ParkingRecordInfo.EntryTime;
                                }

                                int days = (int)duration.TotalDays;
                                int hours = duration.Hours;
                                int minutes = duration.Minutes;

                                if (days > 0)
                                {
                                    ParkingRecordInfo.Duration = $"{days}j {hours}h {minutes}m";
                                }
                                else
                                {
                                    ParkingRecordInfo.Duration = $"{(int)duration.TotalHours}h {minutes}m";
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
            }
        }
    }
}
