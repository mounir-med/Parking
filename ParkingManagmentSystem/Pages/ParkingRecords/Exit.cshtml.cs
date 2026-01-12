using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingRecords
{
    public class ExitModel : PageModel
    {
        public ParkingRecordInfo ParkingRecordInfo = new ParkingRecordInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public ExitModel(IConfiguration configuration)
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

                                // Calculer la durée
                                TimeSpan duration = DateTime.Now - ParkingRecordInfo.EntryTime;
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
            DateTime exitTime = DateTime.Parse(Request.Form["ExitTime"]);

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Récupérer l'heure d'entrée et le SlotId
                    string getSql = "SELECT EntryTime, SlotId FROM ParkingRecords WHERE RecordId = @RecordId";
                    DateTime entryTime;
                    int slotId;

                    using (SqlCommand getCmd = new SqlCommand(getSql, con))
                    {
                        getCmd.Parameters.AddWithValue("@RecordId", recordId);
                        using (SqlDataReader reader = getCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                entryTime = reader.GetDateTime(0);
                                slotId = reader.GetInt32(1);
                            }
                            else
                            {
                                ErrorMessage = "Enregistrement introuvable";
                                OnGet();
                                return Page();
                            }
                        }
                    }

                    // Vérifier que l'heure de sortie est après l'heure d'entrée
                    if (exitTime <= entryTime)
                    {
                        ErrorMessage = "L'heure de sortie doit être après l'heure d'entrée!";
                        OnGet();
                        return Page();
                    }

                    // Mettre à jour l'enregistrement avec l'heure de sortie
                    string updateRecord = "UPDATE ParkingRecords SET ExitTime = @ExitTime WHERE RecordId = @RecordId";
                    using (SqlCommand cmd = new SqlCommand(updateRecord, con))
                    {
                        cmd.Parameters.AddWithValue("@ExitTime", exitTime);
                        cmd.Parameters.AddWithValue("@RecordId", recordId);
                        cmd.ExecuteNonQuery();
                    }

                    // Libérer la place de parking
                    string updateSlot = "UPDATE ParkingSlots SET IsOccupied = 0 WHERE SlotId = @SlotId";
                    using (SqlCommand cmd = new SqlCommand(updateSlot, con))
                    {
                        cmd.Parameters.AddWithValue("@SlotId", slotId);
                        cmd.ExecuteNonQuery();
                    }

                    // ===== CALCUL AUTOMATIQUE DU PRIX =====
                    // ===== CALCUL AUTOMATIQUE DU PRIX =====
                    TimeSpan duration = exitTime - entryTime;

                    // Prix par heure
                    decimal pricePerHour = 10.00m;

                    // Prix par minute
                    decimal pricePerMinute = pricePerHour / 60;

                    // Durée totale en minutes
                    int totalMinutes = (int)Math.Ceiling(duration.TotalMinutes);

                    // Total proportionnel
                    decimal totalPrice = totalMinutes * pricePerMinute;


                    // Mettre à jour le panier avec le prix calculé
                    string updateCartItem = @"UPDATE CartItems 
                                     SET UnitPrice = @UnitPrice, 
                                         TotalPrice = @TotalPrice,
                                         ExitTime = @ExitTime
                                     WHERE RecordId = @RecordId";

                    using (SqlCommand cmd = new SqlCommand(updateCartItem, con))
                    {
                        cmd.Parameters.AddWithValue("@UnitPrice", pricePerHour);
                        cmd.Parameters.AddWithValue("@TotalPrice", totalPrice);
                        cmd.Parameters.AddWithValue("@ExitTime", exitTime);
                        cmd.Parameters.AddWithValue("@RecordId", recordId);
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
