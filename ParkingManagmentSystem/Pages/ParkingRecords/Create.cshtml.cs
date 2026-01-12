using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingRecords
{
    public class CreateModel : PageModel
    {
        public ParkingRecordInfo ParkingRecordInfo = new ParkingRecordInfo();
        public List<VehicleInfo> VehiclesList = new List<VehicleInfo>();
        public List<ParkingSlotInfo> AvailableSlotsList = new List<ParkingSlotInfo>();
        public string ErrorMessage = "";
        public string SuccessMessage = "";

        // Informations utilisateur
        public bool IsAdmin = false;
        public int CurrentUserId = 0;

        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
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

            LoadVehicles();
            LoadAvailableSlots();

            return Page();
        }

        public IActionResult OnPost()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            // Récupérer les informations de l'utilisateur connecté
            string userIdStr = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("RoleName");

            CurrentUserId = int.Parse(userIdStr);
            IsAdmin = userRole == "Admin";

            int vehicleId = int.Parse(Request.Form["VehicleId"]);
            int slotId = int.Parse(Request.Form["SlotId"]);
            DateTime entryTime = DateTime.Parse(Request.Form["EntryTime"]);

            if (vehicleId == 0 || slotId == 0)
            {
                ErrorMessage = "Tous les champs sont obligatoires";
                LoadVehicles();
                LoadAvailableSlots();
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier que l'utilisateur a le droit d'enregistrer ce véhicule
                    if (!IsAdmin)
                    {
                        string checkOwner = "SELECT OwnerId FROM Vehicles WHERE VehicleId = @VehicleId";
                        using (SqlCommand checkCmd = new SqlCommand(checkOwner, con))
                        {
                            checkCmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                            object result = checkCmd.ExecuteScalar();

                            if (result != null && (int)result != CurrentUserId)
                            {
                                ErrorMessage = "Vous ne pouvez enregistrer que vos propres véhicules!";
                                LoadVehicles();
                                LoadAvailableSlots();
                                return Page();
                            }
                        }
                    }

                    // Vérifier si le véhicule est déjà garé
                    string checkVehicle = "SELECT COUNT(*) FROM ParkingRecords WHERE VehicleId = @VehicleId AND ExitTime IS NULL";
                    using (SqlCommand checkCmd = new SqlCommand(checkVehicle, con))
                    {
                        checkCmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Ce véhicule est déjà garé dans le parking!";
                            LoadVehicles();
                            LoadAvailableSlots();
                            return Page();
                        }
                    }

                    // Vérifier si la place est disponible
                    string checkSlot = "SELECT IsOccupied FROM ParkingSlots WHERE SlotId = @SlotId";
                    using (SqlCommand checkCmd = new SqlCommand(checkSlot, con))
                    {
                        checkCmd.Parameters.AddWithValue("@SlotId", slotId);
                        bool isOccupied = (bool)checkCmd.ExecuteScalar();

                        if (isOccupied)
                        {
                            ErrorMessage = "Cette place est déjà occupée!";
                            LoadVehicles();
                            LoadAvailableSlots();
                            return Page();
                        }
                    }

                    // Insérer l'enregistrement
                    string sql = "INSERT INTO ParkingRecords (VehicleId, SlotId, EntryTime) OUTPUT INSERTED.RecordId VALUES (@VehicleId, @SlotId, @EntryTime)";
                    int newRecordId = 0;

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        cmd.Parameters.AddWithValue("@SlotId", slotId);
                        cmd.Parameters.AddWithValue("@EntryTime", entryTime);
                        newRecordId = (int)cmd.ExecuteScalar();
                    }

                    // Mettre à jour le statut de la place
                    string updateSlot = "UPDATE ParkingSlots SET IsOccupied = 1 WHERE SlotId = @SlotId";
                    using (SqlCommand cmd = new SqlCommand(updateSlot, con))
                    {
                        cmd.Parameters.AddWithValue("@SlotId", slotId);
                        cmd.ExecuteNonQuery();
                    }

                    // ===== CRÉATION AUTOMATIQUE DU PANIER =====
                    // Récupérer les informations du véhicule et de la place
                    string vehiclePlate = "";
                    string slotNumber = "";

                    string getVehicleInfo = "SELECT LicensePlate FROM Vehicles WHERE VehicleId = @VehicleId";
                    using (SqlCommand cmd = new SqlCommand(getVehicleInfo, con))
                    {
                        cmd.Parameters.AddWithValue("@VehicleId", vehicleId);
                        vehiclePlate = cmd.ExecuteScalar()?.ToString();
                    }

                    string getSlotInfo = "SELECT SlotNumber FROM ParkingSlots WHERE SlotId = @SlotId";
                    using (SqlCommand cmd = new SqlCommand(getSlotInfo, con))
                    {
                        cmd.Parameters.AddWithValue("@SlotId", slotId);
                        slotNumber = cmd.ExecuteScalar()?.ToString();
                    }

                    // Créer le panier
                    string createCart = @"INSERT INTO Carts (UserId, CreatedAt, Status) 
                                         OUTPUT INSERTED.CartId 
                                         VALUES (@UserId, @CreatedAt, 'Pending')";
                    int newCartId = 0;

                    using (SqlCommand cmd = new SqlCommand(createCart, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        cmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                        newCartId = (int)cmd.ExecuteScalar();
                    }

                    // Ajouter l'article au panier avec les détails de l'enregistrement
                    string addCartItem = @"INSERT INTO CartItems (CartId, RecordId, VehiclePlate, SlotNumber, EntryTime, Quantity, UnitPrice, TotalPrice) 
                                          VALUES (@CartId, @RecordId, @VehiclePlate, @SlotNumber, @EntryTime, 1, 0.00, 0.00)";

                    using (SqlCommand cmd = new SqlCommand(addCartItem, con))
                    {
                        cmd.Parameters.AddWithValue("@CartId", newCartId);
                        cmd.Parameters.AddWithValue("@RecordId", newRecordId);
                        cmd.Parameters.AddWithValue("@VehiclePlate", vehiclePlate);
                        cmd.Parameters.AddWithValue("@SlotNumber", slotNumber);
                        cmd.Parameters.AddWithValue("@EntryTime", entryTime);
                        cmd.ExecuteNonQuery();
                    }
                }

                SuccessMessage = "Entrée enregistrée avec succès! Un panier a été créé automatiquement.";
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                LoadVehicles();
                LoadAvailableSlots();
                return Page();
            }

            return RedirectToPage("/ParkingRecords/ParkingRecords");
        }

        private void LoadVehicles()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    string sql = @"SELECT v.VehicleId, v.LicensePlate, v.VehicleType, v.OwnerId, u.FullName 
                                   FROM Vehicles v
                                   INNER JOIN Users u ON v.OwnerId = u.UserId
                                   WHERE v.VehicleId NOT IN 
                                   (SELECT VehicleId FROM ParkingRecords WHERE ExitTime IS NULL)";

                    // Si l'utilisateur n'est pas admin, filtrer par ses propres véhicules
                    if (!IsAdmin)
                    {
                        sql += " AND v.OwnerId = @UserId";
                    }

                    sql += " ORDER BY v.LicensePlate";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        if (!IsAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        }

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                VehicleInfo vehicle = new VehicleInfo
                                {
                                    VehicleId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    VehicleType = reader.GetString(2),
                                    OwnerId = reader.GetInt32(3),
                                    OwnerName = reader.GetString(4)
                                };
                                VehiclesList.Add(vehicle);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des véhicules: " + ex.Message;
            }
        }

        private void LoadAvailableSlots()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = "SELECT SlotId, SlotNumber, IsOccupied FROM ParkingSlots WHERE IsOccupied = 0 ORDER BY SlotNumber";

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
                                    IsOccupied = reader.GetBoolean(2)
                                };
                                AvailableSlotsList.Add(slot);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des places: " + ex.Message;
            }
        }
    }
}