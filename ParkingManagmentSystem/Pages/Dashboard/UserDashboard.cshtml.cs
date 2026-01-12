using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Dashboard
{
    public class UserDashboardModel : PageModel
    {
        public string ErrorMessage = "";
        public int CurrentUserId = 0;
        public string UserName = "";

        // Statistiques personnelles
        public int MyVehiclesCount = 0;
        public int MyActiveRecords = 0;
        public int MyTotalRecords = 0;
        public int MyRecordsThisMonth = 0;

        // Statistiques d'aujourd'hui
        public int MyTodayEntries = 0;
        public int MyTodayExits = 0;

        // Temps de stationnement
        public string TotalParkingTime = "";
        public string AverageParkingTime = "";

        // Mes enregistrements actifs
        public List<UserActiveRecord> MyActiveRecordsList = new List<UserActiveRecord>();

        // Mes enregistrements récents
        public List<UserRecentRecord> MyRecentRecordsList = new List<UserRecentRecord>();

        // Mes véhicules
        public List<UserVehicle> MyVehiclesList = new List<UserVehicle>();

        private readonly IConfiguration _configuration;

        public UserDashboardModel(IConfiguration configuration)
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

            // Récupérer les informations de l'utilisateur
            string userIdStr = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("RoleName");
            UserName = HttpContext.Session.GetString("UserName") ?? "Utilisateur";

            if (string.IsNullOrEmpty(userIdStr))
            {
                return RedirectToPage("/Users/Login");
            }

            CurrentUserId = int.Parse(userIdStr);

            // Si c'est un admin, le rediriger vers le dashboard admin
            if (userRole == "Admin")
            {
                return RedirectToPage("/Dashboard/AdminDashboard");
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // 1. Mes véhicules
                    string sqlVehicles = @"SELECT COUNT(*) FROM Vehicles WHERE OwnerId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(sqlVehicles, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyVehiclesCount = (int)cmd.ExecuteScalar();
                    }

                    // 2. Mes enregistrements actifs
                    string sqlActive = @"SELECT COUNT(*) 
                                        FROM ParkingRecords pr
                                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                        WHERE v.OwnerId = @UserId AND pr.ExitTime IS NULL";
                    using (SqlCommand cmd = new SqlCommand(sqlActive, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyActiveRecords = (int)cmd.ExecuteScalar();
                    }

                    // 3. Mes enregistrements totaux
                    string sqlTotal = @"SELECT COUNT(*) 
                                       FROM ParkingRecords pr
                                       INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                       WHERE v.OwnerId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(sqlTotal, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyTotalRecords = (int)cmd.ExecuteScalar();
                    }

                    // 4. Mes enregistrements ce mois
                    string sqlMonth = @"SELECT COUNT(*) 
                                       FROM ParkingRecords pr
                                       INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                       WHERE v.OwnerId = @UserId 
                                       AND MONTH(pr.EntryTime) = MONTH(GETDATE()) 
                                       AND YEAR(pr.EntryTime) = YEAR(GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(sqlMonth, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyRecordsThisMonth = (int)cmd.ExecuteScalar();
                    }

                    // 5. Mes entrées aujourd'hui
                    string sqlTodayIn = @"SELECT COUNT(*) 
                                         FROM ParkingRecords pr
                                         INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                         WHERE v.OwnerId = @UserId 
                                         AND CAST(pr.EntryTime AS DATE) = CAST(GETDATE() AS DATE)";
                    using (SqlCommand cmd = new SqlCommand(sqlTodayIn, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyTodayEntries = (int)cmd.ExecuteScalar();
                    }

                    // 6. Mes sorties aujourd'hui
                    string sqlTodayOut = @"SELECT COUNT(*) 
                                          FROM ParkingRecords pr
                                          INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                          WHERE v.OwnerId = @UserId 
                                          AND CAST(pr.ExitTime AS DATE) = CAST(GETDATE() AS DATE)";
                    using (SqlCommand cmd = new SqlCommand(sqlTodayOut, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        MyTodayExits = (int)cmd.ExecuteScalar();
                    }

                    // 7. Calculer le temps total de stationnement
                    string sqlTotalTime = @"SELECT SUM(DATEDIFF(MINUTE, pr.EntryTime, pr.ExitTime))
                                           FROM ParkingRecords pr
                                           INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                           WHERE v.OwnerId = @UserId AND pr.ExitTime IS NOT NULL";
                    using (SqlCommand cmd = new SqlCommand(sqlTotalTime, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        object result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                        {
                            int totalMinutes = Convert.ToInt32(result);
                            int hours = totalMinutes / 60;
                            int minutes = totalMinutes % 60;
                            TotalParkingTime = $"{hours}h {minutes}m";

                            // Calculer la moyenne
                            if (MyTotalRecords > 0)
                            {
                                int avgMinutes = totalMinutes / MyTotalRecords;
                                int avgHours = avgMinutes / 60;
                                int avgMins = avgMinutes % 60;
                                AverageParkingTime = $"{avgHours}h {avgMins}m";
                            }
                        }
                        else
                        {
                            TotalParkingTime = "0h 0m";
                            AverageParkingTime = "0h 0m";
                        }
                    }

                    // 8. Mes enregistrements actifs détaillés
                    string sqlActiveDetails = @"SELECT pr.RecordId, v.LicensePlate, v.VehicleType, 
                                               ps.SlotNumber, pr.EntryTime
                                               FROM ParkingRecords pr
                                               INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                               INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                                               WHERE v.OwnerId = @UserId AND pr.ExitTime IS NULL
                                               ORDER BY pr.EntryTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlActiveDetails, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserActiveRecord record = new UserActiveRecord
                                {
                                    RecordId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    VehicleType = reader.GetString(2),
                                    SlotNumber = reader.GetString(3),
                                    EntryTime = reader.GetDateTime(4)
                                };

                                // Calculer la durée
                                TimeSpan duration = DateTime.Now - record.EntryTime;
                                record.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";

                                MyActiveRecordsList.Add(record);
                            }
                        }
                    }

                    // 9. Mes enregistrements récents (5 derniers terminés)
                    string sqlRecentDetails = @"SELECT TOP 5 pr.RecordId, v.LicensePlate, v.VehicleType, 
                                               ps.SlotNumber, pr.EntryTime, pr.ExitTime
                                               FROM ParkingRecords pr
                                               INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                               INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                                               WHERE v.OwnerId = @UserId AND pr.ExitTime IS NOT NULL
                                               ORDER BY pr.ExitTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlRecentDetails, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserRecentRecord record = new UserRecentRecord
                                {
                                    RecordId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    VehicleType = reader.GetString(2),
                                    SlotNumber = reader.GetString(3),
                                    EntryTime = reader.GetDateTime(4),
                                    ExitTime = reader.GetDateTime(5)
                                };

                                // Calculer la durée
                                TimeSpan duration = record.ExitTime - record.EntryTime;
                                record.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";

                                MyRecentRecordsList.Add(record);
                            }
                        }
                    }

                    // 10. Liste de mes véhicules
                    string sqlMyVehicles = @"SELECT VehicleId, LicensePlate, VehicleType 
                                            FROM Vehicles 
                                            WHERE OwnerId = @UserId
                                            ORDER BY VehicleId DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlMyVehicles, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserVehicle vehicle = new UserVehicle
                                {
                                    VehicleId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    VehicleType = reader.GetString(2)
                                };
                                MyVehiclesList.Add(vehicle);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement du tableau de bord: " + ex.Message;
            }

            return Page();
        }
    }

    public class UserActiveRecord
    {
        public int RecordId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public string SlotNumber { get; set; }
        public DateTime EntryTime { get; set; }
        public string Duration { get; set; }
    }

    public class UserRecentRecord
    {
        public int RecordId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public string SlotNumber { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime ExitTime { get; set; }
        public string Duration { get; set; }
    }

    public class UserVehicle
    {
        public int VehicleId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
    }
}