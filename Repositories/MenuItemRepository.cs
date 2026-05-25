using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using FORK.Models;

namespace FORK.Repositories
{
    public class MenuItemRepository : IMenuItemRepository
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

        public MenuItem GetMenuItemWithOptions(int menuItemId)
        {
            MenuItem menuItem = null;

            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT m.MenuItemID, m.Name, m.Description, m.Price, m.CategoryID, m.CurrentStockQuantity, m.IsActive,
                           c.OptionID, c.OptionName
                    FROM MenuItems m
                    LEFT JOIN MenuItemCustomizations mc ON m.MenuItemID = mc.MenuItemID
                    LEFT JOIN CustomizationOptions c ON mc.OptionID = c.OptionID
                    WHERE m.MenuItemID = @MenuItemID AND m.IsActive = 1";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MenuItemID", menuItemId);
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (menuItem == null)
                            {
                                menuItem = MapToMenuItem(reader);
                            }

                            // If there is an associated CustomizationOption (LEFT JOIN handles items with no options)
                            if (!reader.IsDBNull(reader.GetOrdinal("OptionID")))
                            {
                                menuItem.AllowedOptions.Add(new CustomizationOption
                                {
                                    OptionID = reader.GetInt32(reader.GetOrdinal("OptionID")),
                                    OptionName = reader.GetString(reader.GetOrdinal("OptionName"))
                                });
                            }
                        }
                    }
                }
            }

            return menuItem;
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

        public List<MenuItem> GetAllMenuItemsAdmin()
        {
            var menuItems = new List<MenuItem>();

            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT MenuItemID, Name, Description, Price, CategoryID, CurrentStockQuantity, IsActive 
                    FROM MenuItems";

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

        public void UpdateMenuItemAdmin(int id, decimal newPrice, int newStock, bool isActive)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string query = "UPDATE MenuItems SET Price = @price, CurrentStockQuantity = @stock, IsActive = @isActive WHERE MenuItemID = @id";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@price", newPrice);
                    command.Parameters.AddWithValue("@stock", newStock);
                    command.Parameters.AddWithValue("@isActive", isActive);
                    command.Parameters.AddWithValue("@id", id);

                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
