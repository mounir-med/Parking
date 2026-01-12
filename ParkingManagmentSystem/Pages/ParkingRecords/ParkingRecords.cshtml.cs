using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingRecords
{
    public class ParkingRecordsModel : PageModel
    {
        public List<ParkingRecordInfo> ListActiveRecords = new List<ParkingRecordInfo>();
        public List<ParkingRecordInfo> ListCompletedRecords = new List<ParkingRecordInfo>();
        public string SuccessMessage = "";
        public string ErrorMessage = "";

        // Statistiques
        public int ActiveRecords = 0;
        public int TodayEntries = 0;
        public int TodayExits = 0;

        // Compteur du panier
        public int CartItemsCount { get; set; } = 0;

        // Filtres
        public string FilterStatus = "all";
        public string FilterDate = "";

        // Informations utilisateur
        public bool IsAdmin = false;
        public int CurrentUserId = 0;

        private readonly IConfiguration _configuration;

        public ParkingRecordsModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            // Récupérer les informations de l'utilisateur connecté
            string userIdStr = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("RoleName");

            if (string.IsNullOrEmpty(userIdStr))
            {
                return RedirectToPage("/Users/Login");
            }

            CurrentUserId = int.Parse(userIdStr);
            IsAdmin = userRole == "Admin";

            FilterStatus = Request.Query["status"];
            FilterDate = Request.Query["date"];

            if (string.IsNullOrEmpty(FilterStatus))
                FilterStatus = "all";

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Enregistrements actifs (en cours)
                    string sqlActive = @"
                        SELECT pr.RecordId, pr.VehicleId, v.LicensePlate, v.VehicleType, 
                               pr.SlotId, ps.SlotNumber, pr.EntryTime, pr.ExitTime
                        FROM ParkingRecords pr
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE pr.ExitTime IS NULL";

                    // Si l'utilisateur n'est pas admin, filtrer par ses véhicules
                    if (!IsAdmin)
                    {
                        sqlActive += " AND v.OwnerId = @UserId";
                    }

                    sqlActive += " ORDER BY pr.EntryTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlActive, con))
                    {
                        if (!IsAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        }

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ParkingRecordInfo record = new ParkingRecordInfo
                                {
                                    RecordId = reader.GetInt32(0),
                                    VehicleId = reader.GetInt32(1),
                                    LicensePlate = reader.GetString(2),
                                    VehicleType = reader.GetString(3),
                                    SlotId = reader.GetInt32(4),
                                    SlotNumber = reader.GetString(5),
                                    EntryTime = reader.GetDateTime(6),
                                    ExitTime = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                                    Status = "En cours"
                                };

                                // Calculer la durée
                                TimeSpan duration = DateTime.Now - record.EntryTime;
                                record.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";

                                ListActiveRecords.Add(record);
                            }
                        }
                    }

                    // Enregistrements terminés
                    string sqlCompleted = @"
                        SELECT pr.RecordId, pr.VehicleId, v.LicensePlate, v.VehicleType, 
                               pr.SlotId, ps.SlotNumber, pr.EntryTime, pr.ExitTime
                        FROM ParkingRecords pr
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE pr.ExitTime IS NOT NULL";

                    // Si l'utilisateur n'est pas admin, filtrer par ses véhicules
                    if (!IsAdmin)
                    {
                        sqlCompleted += " AND v.OwnerId = @UserId";
                    }

                    if (!string.IsNullOrEmpty(FilterDate))
                    {
                        sqlCompleted += " AND CAST(pr.EntryTime AS DATE) = @date";
                    }

                    sqlCompleted += " ORDER BY pr.ExitTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlCompleted, con))
                    {
                        if (!IsAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        }

                        if (!string.IsNullOrEmpty(FilterDate))
                        {
                            cmd.Parameters.AddWithValue("@date", FilterDate);
                        }

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ParkingRecordInfo record = new ParkingRecordInfo
                                {
                                    RecordId = reader.GetInt32(0),
                                    VehicleId = reader.GetInt32(1),
                                    LicensePlate = reader.GetString(2),
                                    VehicleType = reader.GetString(3),
                                    SlotId = reader.GetInt32(4),
                                    SlotNumber = reader.GetString(5),
                                    EntryTime = reader.GetDateTime(6),
                                    ExitTime = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                                    Status = "Terminé"
                                };

                                // Calculer la durée totale
                                if (record.ExitTime.HasValue)
                                {
                                    TimeSpan duration = record.ExitTime.Value - record.EntryTime;
                                    record.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";
                                }

                                ListCompletedRecords.Add(record);
                            }
                        }
                    }

                    // Calculer les statistiques
                    ActiveRecords = ListActiveRecords.Count;

                    // Entrées aujourd'hui
                    string sqlTodayEntries = @"SELECT COUNT(*) 
                                               FROM ParkingRecords pr
                                               INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                               WHERE CAST(pr.EntryTime AS DATE) = CAST(GETDATE() AS DATE)";

                    if (!IsAdmin)
                    {
                        sqlTodayEntries += " AND v.OwnerId = @UserId";
                    }

                    using (SqlCommand cmd = new SqlCommand(sqlTodayEntries, con))
                    {
                        if (!IsAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        }
                        TodayEntries = (int)cmd.ExecuteScalar();
                    }

                    // Sorties aujourd'hui
                    string sqlTodayExits = @"SELECT COUNT(*) 
                                             FROM ParkingRecords pr
                                             INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                             WHERE CAST(pr.ExitTime AS DATE) = CAST(GETDATE() AS DATE)";

                    if (!IsAdmin)
                    {
                        sqlTodayExits += " AND v.OwnerId = @UserId";
                    }

                    using (SqlCommand cmd = new SqlCommand(sqlTodayExits, con))
                    {
                        if (!IsAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        }
                        TodayExits = (int)cmd.ExecuteScalar();
                    }
                }

                // Charger le compteur du panier
                LoadCartItemsCount();
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des enregistrements: " + ex.Message;
            }

            return Page();
        }

        private void LoadCartItemsCount()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Compter les articles du panier actif de l'utilisateur
                    string sql = @"SELECT COUNT(ci.CartItemId) 
                                  FROM CartItems ci
                                  INNER JOIN Carts c ON ci.CartId = c.CartId
                                  WHERE c.UserId = @UserId AND c.Status = 'Pending'";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        object result = cmd.ExecuteScalar();
                        CartItemsCount = result != null ? (int)result : 0;
                    }
                }
            }
            catch (Exception ex)
            {
                // En cas d'erreur, on laisse le compteur à 0
                CartItemsCount = 0;
            }
        }
    }
}