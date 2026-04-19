using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using FORK.Models;

namespace FORK.Repositories
{
    public class MenuItemRepository
    {
        private readonly string _connectionString;

        public MenuItemRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new ArgumentNullException(nameof(configuration), "Connection string is missing.");
        }

        public List<MenuItem> GetActiveMenu()
        {
            var menuItems = new List<MenuItem>();

            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT MenuItemID, Name, Description, Price, CategoryID, CurrentStockQuantity, IsActive 
                    FROM MenuItems 
                    WHERE IsActive = 1 AND CurrentStockQuantity > 0";

                using (var command = new SqlCommand(query, connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            menuItems.Add(MapToMenuItem(reader));
                        }
                    }
                }
            }

            return menuItems;
        }

        public MenuItem GetMenuItemById(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT MenuItemID, Name, Description, Price, CategoryID, CurrentStockQuantity, IsActive 
                    FROM MenuItems 
                    WHERE MenuItemID = @MenuItemID AND IsActive = 1 AND CurrentStockQuantity > 0";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MenuItemID", id);
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapToMenuItem(reader);
                        }
                    }
                }
            }
            return null;
        }

        private MenuItem MapToMenuItem(SqlDataReader reader)
        {
            return new MenuItem
            {
                MenuItemID = reader.GetInt32(reader.GetOrdinal("MenuItemID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
                Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                CategoryID = reader.GetInt32(reader.GetOrdinal("CategoryID")),
                CurrentStockQuantity = reader.GetInt32(reader.GetOrdinal("CurrentStockQuantity")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }

        public void SoftDeleteMenuItem(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string query = "UPDATE MenuItems SET IsActive = 0 WHERE MenuItemID = @MenuItemID";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MenuItemID", id);

                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }

        public void RestockItem(int id, int addedQuantity)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string query = "UPDATE MenuItems SET CurrentStockQuantity = CurrentStockQuantity + @AddedQuantity WHERE MenuItemID = @MenuItemID";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MenuItemID", id);
                    command.Parameters.AddWithValue("@AddedQuantity", addedQuantity);

                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
