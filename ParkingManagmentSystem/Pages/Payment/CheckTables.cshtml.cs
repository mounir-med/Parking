using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Payment
{
    public class CheckTablesModel : PageModel
    {
        private readonly IConfiguration _configuration;
        public string TablesInfo = "";

        public CheckTablesModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    
                    // Vérifier les tables existantes
                    string sqlTables = @"
                        SELECT TABLE_NAME 
                        FROM INFORMATION_SCHEMA.TABLES 
                        WHERE TABLE_TYPE = 'BASE TABLE'
                        ORDER BY TABLE_NAME";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlTables, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            TablesInfo += "=== TABLES EXISTANTES ===\n";
                            while (reader.Read())
                            {
                                TablesInfo += $"- {reader.GetString(0)}\n";
                            }
                        }
                    }

                    // Vérifier si la table Payments existe
                    string sqlCheckPayments = @"
                        SELECT COUNT(*) 
                        FROM INFORMATION_SCHEMA.TABLES 
                        WHERE TABLE_NAME = 'Payments'";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlCheckPayments, con))
                    {
                        int paymentsExists = (int)cmd.ExecuteScalar();
                        TablesInfo += $"\n=== TABLE PAYMENTS ===\n";
                        TablesInfo += $"Existe: {(paymentsExists > 0 ? "OUI" : "NON")}\n";
                        
                        if (paymentsExists == 0)
                        {
                            TablesInfo += "\nLa table Payments doit être créée !\n";
                        }
                    }

                    // Si Payments n'existe pas, vérifier la structure des autres tables importantes
                    string sqlCartItems = @"
                        SELECT COLUMN_NAME, DATA_TYPE 
                        FROM INFORMATION_SCHEMA.COLUMNS 
                        WHERE TABLE_NAME = 'CartItems'
                        ORDER BY ORDINAL_POSITION";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlCartItems, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            TablesInfo += "\n=== STRUCTURE CARTITEMS ===\n";
                            while (reader.Read())
                            {
                                TablesInfo += $"- {reader.GetString(0)} ({reader.GetString(1)})\n";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TablesInfo += $"ERREUR: {ex.Message}";
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    
                    // Créer la table Payments
                    string createPaymentsTable = @"
                        CREATE TABLE Payments (
                            PaymentId int IDENTITY(1,1) PRIMARY KEY,
                            UserId int NOT NULL,
                            Amount decimal(10,2) NOT NULL,
                            PaymentDate datetime NOT NULL,
                            PaymentMethod nvarchar(50) NOT NULL,
                            Status nvarchar(20) NOT NULL DEFAULT 'Completed',
                            CreatedAt datetime DEFAULT GETDATE()
                        )";
                    
                    using (SqlCommand cmd = new SqlCommand(createPaymentsTable, con))
                    {
                        cmd.ExecuteNonQuery();
                        TablesInfo = "Table Payments créée avec succès !";
                    }
                }
            }
            catch (Exception ex)
            {
                TablesInfo = $"Erreur lors de la création de la table: {ex.Message}";
            }

            return Page();
        }
    }
}