using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Dashboard
{
    public class AdminDashboardModel : PageModel
    {
        public string ErrorMessage = "";

        // Statistiques globales
        public int TotalUsers = 0;
        public int TotalVehicles = 0;
        public int TotalParkingSlots = 0;
        public int OccupiedSlots = 0;
        public int FreeSlots = 0;
        public int OccupancyRate = 0;

        // Statistiques des enregistrements
        public int ActiveRecords = 0;
        public int TodayEntries = 0;
        public int TodayExits = 0;
        public int TotalRecordsThisMonth = 0;

        // Statistiques des utilisateurs
        public int AdminCount = 0;
        public int UserCount = 0;

        // Revenus (si applicable)
        public decimal TodayRevenue = 0;
        public decimal MonthRevenue = 0;

        // Activit�s r�centes
        public List<RecentActivity> RecentActivities = new List<RecentActivity>();

        private readonly IConfiguration _configuration;

        public AdminDashboardModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // V�rifier si l'utilisateur est connect�
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            // V�rifier si l'utilisateur est Admin
            string userRole = HttpContext.Session.GetString("RoleName");
            if (userRole != "Admin")
            {
                return RedirectToPage("/Dashboard/UserDashboard");
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // 1. Statistiques des utilisateurs
                    string sqlUsers = "SELECT COUNT(*) FROM Users";
                    using (SqlCommand cmd = new SqlCommand(sqlUsers, con))
                    {
                        TotalUsers = (int)cmd.ExecuteScalar();
                    }

                    string sqlAdmins = "SELECT COUNT(*) FROM Users u INNER JOIN Roles r ON u.RoleId = r.RoleId WHERE r.RoleName = 'Admin'";
                    using (SqlCommand cmd = new SqlCommand(sqlAdmins, con))
                    {
                        AdminCount = (int)cmd.ExecuteScalar();
                    }

                    UserCount = TotalUsers - AdminCount;

                    // 2. Statistiques des v�hicules
                    string sqlVehicles = "SELECT COUNT(*) FROM Vehicles";
                    using (SqlCommand cmd = new SqlCommand(sqlVehicles, con))
                    {
                        TotalVehicles = (int)cmd.ExecuteScalar();
                    }

                    // 3. Statistiques des places de parking
                    string sqlSlots = "SELECT COUNT(*) FROM ParkingSlots";
                    using (SqlCommand cmd = new SqlCommand(sqlSlots, con))
                    {
                        TotalParkingSlots = (int)cmd.ExecuteScalar();
                    }

                    string sqlOccupied = "SELECT COUNT(*) FROM ParkingSlots WHERE IsOccupied = 1";
                    using (SqlCommand cmd = new SqlCommand(sqlOccupied, con))
                    {
                        OccupiedSlots = (int)cmd.ExecuteScalar();
                    }

                    FreeSlots = TotalParkingSlots - OccupiedSlots;
                    OccupancyRate = TotalParkingSlots > 0 ? (OccupiedSlots * 100) / TotalParkingSlots : 0;

                    // 4. Enregistrements actifs
                    string sqlActive = "SELECT COUNT(*) FROM ParkingRecords WHERE ExitTime IS NULL";
                    using (SqlCommand cmd = new SqlCommand(sqlActive, con))
                    {
                        ActiveRecords = (int)cmd.ExecuteScalar();
                    }

                    // 5. Entr�es aujourd'hui
                    string sqlTodayEntries = "SELECT COUNT(*) FROM ParkingRecords WHERE CAST(EntryTime AS DATE) = CAST(GETDATE() AS DATE)";
                    using (SqlCommand cmd = new SqlCommand(sqlTodayEntries, con))
                    {
                        TodayEntries = (int)cmd.ExecuteScalar();
                    }

                    // 6. Sorties aujourd'hui
                    string sqlTodayExits = "SELECT COUNT(*) FROM ParkingRecords WHERE CAST(ExitTime AS DATE) = CAST(GETDATE() AS DATE)";
                    using (SqlCommand cmd = new SqlCommand(sqlTodayExits, con))
                    {
                        TodayExits = (int)cmd.ExecuteScalar();
                    }

                    // 7. Enregistrements ce mois
                    string sqlMonthRecords = @"SELECT COUNT(*) FROM ParkingRecords 
                                               WHERE MONTH(EntryTime) = MONTH(GETDATE()) 
                                               AND YEAR(EntryTime) = YEAR(GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(sqlMonthRecords, con))
                    {
                        TotalRecordsThisMonth = (int)cmd.ExecuteScalar();
                    }

                    // 8. Calcul des revenus depuis la table Carts
                    string sqlTodayRevenue = @"
                        SELECT ISNULL(SUM(TotalAmount), 0)
                        FROM Carts
                        WHERE Status = 'Completed' 
                        AND CAST(CreatedAt AS DATE) = CAST(GETDATE() AS DATE)";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlTodayRevenue, con))
                    {
                        TodayRevenue = (decimal)cmd.ExecuteScalar();
                    }

                    // 9. Calcul des revenus du mois depuis la table Carts
                    string sqlMonthRevenue = @"
                        SELECT ISNULL(SUM(TotalAmount), 0)
                        FROM Carts
                        WHERE Status = 'Completed' 
                        AND MONTH(CreatedAt) = MONTH(GETDATE()) 
                        AND YEAR(CreatedAt) = YEAR(GETDATE())";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlMonthRevenue, con))
                    {
                        MonthRevenue = (decimal)cmd.ExecuteScalar();
                    }

                    // 10. Activités récentes (derniers enregistrements)
                    string sqlRecent = @"SELECT TOP 10 pr.RecordId, v.LicensePlate, ps.SlotNumber, 
                                        pr.EntryTime, pr.ExitTime, u.FullName
                                        FROM ParkingRecords pr
                                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                                        INNER JOIN Users u ON v.OwnerId = u.UserId
                                        ORDER BY pr.EntryTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlRecent, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                RecentActivity activity = new RecentActivity
                                {
                                    RecordId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    SlotNumber = reader.GetString(2),
                                    EntryTime = reader.GetDateTime(3),
                                    ExitTime = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                                    UserName = reader.GetString(5)
                                };
                                RecentActivities.Add(activity);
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

    public class RecentActivity
    {
        public int RecordId { get; set; }
        public string LicensePlate { get; set; }
        public string SlotNumber { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime? ExitTime { get; set; }
        public string UserName { get; set; }
    }
}