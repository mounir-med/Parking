using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingRecords
{
    public class DeleteModel : PageModel
    {
        public ParkingRecordInfo ParkingRecordInfo = new ParkingRecordInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public DeleteModel(IConfiguration configuration)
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

                                ParkingRecordInfo.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";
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

        public IActionResult OnPost()
        {
            int recordId = int.Parse(Request.Form["RecordId"]);

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier si l'enregistrement est en cours
                    string checkSql = "SELECT ExitTime, SlotId FROM ParkingRecords WHERE RecordId = @RecordId";
                    DateTime? exitTime = null;
                    int slotId = 0;

                    using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                    {
                        checkCmd.Parameters.AddWithValue("@RecordId", recordId);
                        using (SqlDataReader reader = checkCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                exitTime = reader.IsDBNull(0) ? null : reader.GetDateTime(0);
                                slotId = reader.GetInt32(1);
                            }
                        }
                    }

                    // Si l'enregistrement est en cours, libérer la place
                    if (!exitTime.HasValue && slotId > 0)
                    {
                        string updateSlot = "UPDATE ParkingSlots SET IsOccupied = 0 WHERE SlotId = @SlotId";
                        using (SqlCommand updateCmd = new SqlCommand(updateSlot, con))
                        {
                            updateCmd.Parameters.AddWithValue("@SlotId", slotId);
                            updateCmd.ExecuteNonQuery();
                        }
                    }

                    // Supprimer l'enregistrement
                    string sql = "DELETE FROM ParkingRecords WHERE RecordId = @id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", recordId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                OnGet();
                return Page();
            }

            return RedirectToPage("/ParkingRecords/ParkingRecords");
        }
    }
}
