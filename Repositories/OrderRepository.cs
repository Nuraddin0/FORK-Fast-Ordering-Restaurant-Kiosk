using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using FORK.Models;

namespace FORK.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<OrderRepository> _logger;

        public OrderRepository(IConfiguration configuration, ILogger<OrderRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new ArgumentNullException(nameof(configuration), "Connection string is missing.");
            _logger = logger;
        }
#region Place Order Transaction Focus
        public async Task PlaceOrder(Order newOrder, List<OrderDetail> orderDetails)
        {
            _logger.LogInformation("Attempting to place a new order with {ItemCount} items. Total Amount: {TotalAmount}", orderDetails.Count, newOrder.TotalAmount);

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var sqlBuilder = new System.Text.StringBuilder();
                sqlBuilder.AppendLine("BEGIN TRY");
                sqlBuilder.AppendLine("    BEGIN TRANSACTION;");

                for (int i = 0; i < orderDetails.Count; i++)
                {
                    sqlBuilder.AppendLine($"    DECLARE @stock_{i} INT;");
                    sqlBuilder.AppendLine($"    SELECT @stock_{i} = CurrentStockQuantity FROM MenuItems WITH (UPDLOCK) WHERE MenuItemID = @MenuItemID_{i};");
                    sqlBuilder.AppendLine($"    IF @stock_{i} < @Quantity_{i}");
                    sqlBuilder.AppendLine("    BEGIN");
                    sqlBuilder.AppendLine($"        ROLLBACK TRANSACTION;");
                    sqlBuilder.AppendLine($"        THROW 51000, 'Sorry, one of the items is out of stock.', 1;");
                    sqlBuilder.AppendLine("    END");
                    sqlBuilder.AppendLine($"    UPDATE MenuItems SET CurrentStockQuantity = CurrentStockQuantity - @Quantity_{i} WHERE MenuItemID = @MenuItemID_{i};");
                }

                sqlBuilder.AppendLine("    INSERT INTO Orders (OrderTimestamp, TotalAmount, CurrentState, EstimatedWaitTime)");
                sqlBuilder.AppendLine("    VALUES (GETDATE(), @TotalAmount, @CurrentState, @EstimatedWaitTime);");
                sqlBuilder.AppendLine("    SET @NewOrderOutputId = SCOPE_IDENTITY();");

                for (int i = 0; i < orderDetails.Count; i++)
                {
                    sqlBuilder.AppendLine("    INSERT INTO OrderDetails (OrderID, MenuItemID, Quantity, UnitSnapshotPrice, CustomizationFlags)");
                    sqlBuilder.AppendLine($"    VALUES (@NewOrderOutputId, @MenuItemID_{i}, @Quantity_{i}, @UnitSnapshotPrice_{i}, @CustomizationFlags_{i});");
                }

                sqlBuilder.AppendLine("    COMMIT TRANSACTION;");
                sqlBuilder.AppendLine("END TRY");
                sqlBuilder.AppendLine("BEGIN CATCH");
                sqlBuilder.AppendLine("    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;");
                sqlBuilder.AppendLine("    THROW;");
                sqlBuilder.AppendLine("END CATCH");

                using (var command = new SqlCommand(sqlBuilder.ToString(), connection))
                {
                    command.Parameters.AddWithValue("@TotalAmount", newOrder.TotalAmount);
                    command.Parameters.AddWithValue("@CurrentState", string.IsNullOrEmpty(newOrder.CurrentState) ? "Pending" : newOrder.CurrentState);
                    command.Parameters.AddWithValue("@EstimatedWaitTime", (object)newOrder.EstimatedWaitTime ?? DBNull.Value);

                    var outputIdParam = new SqlParameter("@NewOrderOutputId", System.Data.SqlDbType.Int)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(outputIdParam);

                    for (int i = 0; i < orderDetails.Count; i++)
                    {
                        command.Parameters.AddWithValue($"@MenuItemID_{i}", orderDetails[i].MenuItemID);
                        command.Parameters.AddWithValue($"@Quantity_{i}", orderDetails[i].Quantity);
                        command.Parameters.AddWithValue($"@UnitSnapshotPrice_{i}", orderDetails[i].UnitSnapshotPrice);
                        command.Parameters.AddWithValue($"@CustomizationFlags_{i}", (object)orderDetails[i].CustomizationFlags ?? DBNull.Value);
                    }

                    try
                    {
                        await command.ExecuteNonQueryAsync();
                        newOrder.OrderID = (int)command.Parameters["@NewOrderOutputId"].Value;

                        foreach (var detail in orderDetails)
                        {
                            detail.OrderID = newOrder.OrderID;
                        }

                        _logger.LogInformation("Order successfully placed. OrderID: {OrderID}", newOrder.OrderID);
                    }
                    catch (SqlException ex)
                    {
                        _logger.LogError(ex, "A database error occurred while placing the order.");
                        throw new System.Exception("Sorry, one of the items is out of stock.", ex);
                    }
                }
            }
        }
#endregion
        public List<Order> GetActiveOrders()
        {
            var dict = new Dictionary<int, Order>();

            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT o.OrderID, o.OrderTimestamp, o.TotalAmount, o.CurrentState, o.EstimatedWaitTime,
                           od.OrderDetailID, od.MenuItemID, od.Quantity, od.UnitSnapshotPrice, od.CustomizationFlags,
                           m.Name AS ItemName
                    FROM Orders o
                    INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
                    INNER JOIN MenuItems m ON od.MenuItemID = m.MenuItemID
                    WHERE o.CurrentState IN ('Pending', 'Preparing')
                    ORDER BY o.OrderTimestamp ASC";

                using (var command = new SqlCommand(query, connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int orderId = reader.GetInt32(reader.GetOrdinal("OrderID"));

                            if (!dict.TryGetValue(orderId, out var order))
                            {
                                order = new Order
                                {
                                    OrderID = orderId,
                                    OrderTimestamp = reader.GetDateTime(reader.GetOrdinal("OrderTimestamp")),
                                    TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount")),
                                    CurrentState = reader.GetString(reader.GetOrdinal("CurrentState")),
                                    EstimatedWaitTime = reader.IsDBNull(reader.GetOrdinal("EstimatedWaitTime")) ? null : reader.GetInt32(reader.GetOrdinal("EstimatedWaitTime"))
                                };
                                dict.Add(orderId, order);
                            }

                            var detail = new OrderDetail
                            {
                                OrderDetailID = reader.GetInt32(reader.GetOrdinal("OrderDetailID")),
                                OrderID = orderId,
                                MenuItemID = reader.GetInt32(reader.GetOrdinal("MenuItemID")),
                                Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                                UnitSnapshotPrice = reader.GetDecimal(reader.GetOrdinal("UnitSnapshotPrice")),
                                CustomizationFlags = reader.IsDBNull(reader.GetOrdinal("CustomizationFlags")) ? null : reader.GetString(reader.GetOrdinal("CustomizationFlags")),
                                ItemName = reader.GetString(reader.GetOrdinal("ItemName"))
                            };

                            order.Details.Add(detail);
                        }
                    }
                }
            }

            return new List<Order>(dict.Values);
        }

                public void UpdateOrderStatus(int orderId, string newState)
                {
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        string query = "UPDATE Orders SET CurrentState = @State WHERE OrderID = @OrderID";

                        // Task 2: Log the start time if transitioning to 'Preparing'
                        if (newState == "Preparing")
                        {
                            query = "UPDATE Orders SET CurrentState = @State, PreparingStartedAt = GETDATE() WHERE OrderID = @OrderID";
                        }

                        using (var command = new SqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@State", newState);
                            command.Parameters.AddWithValue("@OrderID", orderId);
                            connection.Open();
                            command.ExecuteNonQuery();
                        }
                    }
                }

                        public int CalculateEstimatedWaitTime(List<CartItem> incomingCart = null)
                        {
                            double totalWaitTime = 0.0;
                            double baseTime = 2.0;

                            using (var connection = new SqlConnection(_connectionString))
                            {
                                string query = @"
                                    SELECT 
                                        o.OrderID, o.CurrentState, o.PreparingStartedAt, 
                                        m.CategoryID, od.Quantity
                                    FROM Orders o
                                    INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
                                    INNER JOIN MenuItems m ON od.MenuItemID = m.MenuItemID
                                    WHERE o.CurrentState IN ('Pending', 'Preparing')";

                                var orderLoads = new Dictionary<int, (string State, DateTime? StartedAt, double Load)>();

                                using (var command = new SqlCommand(query, connection))
                                {
                                    connection.Open();
                                    using (var reader = command.ExecuteReader())
                                    {
                                        while (reader.Read())
                                        {
                                            int orderId = reader.GetInt32(reader.GetOrdinal("OrderID"));
                                            string state = reader.GetString(reader.GetOrdinal("CurrentState"));
                                            DateTime? startedAt = reader.IsDBNull(reader.GetOrdinal("PreparingStartedAt")) 
                                                ? (DateTime?)null 
                                                : reader.GetDateTime(reader.GetOrdinal("PreparingStartedAt"));
                                            int categoryId = reader.GetInt32(reader.GetOrdinal("CategoryID"));
                                            int quantity = reader.GetInt32(reader.GetOrdinal("Quantity"));

                                            if (!orderLoads.ContainsKey(orderId))
                                            {
                                                orderLoads[orderId] = (state, startedAt, 0.0);
                                            }

                                            // Update the theoretical load for this order based on category rules
                                            double currentLoad = orderLoads[orderId].Load;
                                            if (categoryId == 1) currentLoad += (quantity * 1.5);
                                            else if (categoryId == 2) currentLoad += (quantity * 0.5);

                                            orderLoads[orderId] = (state, startedAt, currentLoad);
                                        }
                                    }
                                }

                                DateTime now = DateTime.Now;

                                foreach (var kvp in orderLoads)
                                {
                                    var data = kvp.Value;
                                    if (data.State == "Pending")
                                    {
                                        totalWaitTime += data.Load;
                                    }
                                    else if (data.State == "Preparing")
                                    {
                                        if (data.StartedAt.HasValue)
                                        {
                                            double elapsedMinutes = (now - data.StartedAt.Value).TotalMinutes;
                                            // Time decay mechanism: Reduce expected wait time based on time spent in kitchen
                                            double remainingTime = Math.Max(0.0, data.Load - elapsedMinutes);
                                            totalWaitTime += remainingTime;
                                        }
                                        else
                                        {
                                            // Fallback if PreparingStartedAt was not recorded
                                            totalWaitTime += data.Load; 
                                        }
                                    }
                                }
                            }

                            // 2. Add current incoming order load
                            if(incomingCart != null)
                            {
                                using (var connection = new SqlConnection(_connectionString))
                                {
                                    connection.Open();
                                    foreach(var cartItem in incomingCart)
                                    {
                                        var cmd = new SqlCommand("SELECT CategoryID FROM MenuItems WHERE MenuItemID = @id", connection);
                                        cmd.Parameters.AddWithValue("@id", cartItem.MenuItemID);
                                        var categoryId = (int?)cmd.ExecuteScalar();
                                        if(categoryId.HasValue)
                                        {
                                            if (categoryId.Value == 1) totalWaitTime += (cartItem.Quantity * 1.5);
                                            else if (categoryId.Value == 2) totalWaitTime += (cartItem.Quantity * 0.5);
                                        }
                                    }
                                }
                            }

                            return (int)Math.Ceiling(totalWaitTime + baseTime);
                        }

                        public DashboardStats GetDashboardStats()
                        {
                            var stats = new DashboardStats();

                            using (var connection = new SqlConnection(_connectionString))
                            {
                                connection.Open();

                                // 1) & 2) TotalRevenue and TotalOrders
                                string statsQuery = @"
                                    SELECT ISNULL(SUM(TotalAmount), 0) AS Revenue, COUNT(OrderID) AS OrderCount
                                    FROM Orders
                                    WHERE CAST(OrderTimestamp AS DATE) = CAST(GETDATE() AS DATE) 
                                    AND CurrentState IN ('Pending', 'Preparing', 'Completed', 'Ready')";

                                using (var command = new SqlCommand(statsQuery, connection))
                                {
                                    using (var reader = command.ExecuteReader())
                                    {
                                        if (reader.Read())
                                        {
                                            stats.TotalRevenue = reader.GetDecimal(reader.GetOrdinal("Revenue"));
                                            stats.TotalOrders = reader.GetInt32(reader.GetOrdinal("OrderCount"));
                                        }
                                    }
                                }

                                // 3) Top 3 Selling Items
                                string topProductsQuery = @"
                                    SELECT TOP 3 m.Name, SUM(od.Quantity) AS TotalQty
                                    FROM OrderDetails od
                                    INNER JOIN MenuItems m ON od.MenuItemID = m.MenuItemID
                                    GROUP BY m.Name
                                    ORDER BY SUM(od.Quantity) DESC";

                                using (var command = new SqlCommand(topProductsQuery, connection))
                                {
                                    using (var reader = command.ExecuteReader())
                                    {
                                        while (reader.Read())
                                        {
                                            stats.TopProducts.Add(new TopProduct
                                            {
                                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                                TotalQty = reader.GetInt32(reader.GetOrdinal("TotalQty"))
                                            });
                                        }
                                    }
                                }
                            }

                            return stats;
                        }

        public Order GetOrderById(int orderId)
        {
            Order order = null;

            using (var connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT o.OrderID, o.OrderTimestamp, o.TotalAmount, o.CurrentState, o.EstimatedWaitTime,
                           od.OrderDetailID, od.MenuItemID, od.Quantity, od.UnitSnapshotPrice, od.CustomizationFlags,
                           m.Name AS ItemName
                    FROM Orders o
                    LEFT JOIN OrderDetails od ON o.OrderID = od.OrderID
                    LEFT JOIN MenuItems m ON od.MenuItemID = m.MenuItemID
                    WHERE o.OrderID = @OrderID";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@OrderID", orderId);
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (order == null)
                            {
                                order = new Order
                                {
                                    OrderID = reader.GetInt32(reader.GetOrdinal("OrderID")),
                                    OrderTimestamp = reader.GetDateTime(reader.GetOrdinal("OrderTimestamp")),
                                    TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount")),
                                    CurrentState = reader.GetString(reader.GetOrdinal("CurrentState")),
                                    EstimatedWaitTime = reader.IsDBNull(reader.GetOrdinal("EstimatedWaitTime")) ? null : reader.GetInt32(reader.GetOrdinal("EstimatedWaitTime"))
                                };
                            }

                            if (!reader.IsDBNull(reader.GetOrdinal("OrderDetailID")))
                            {
                                order.Details.Add(new OrderDetail
                                {
                                    OrderDetailID = reader.GetInt32(reader.GetOrdinal("OrderDetailID")),
                                    OrderID = orderId,
                                    MenuItemID = reader.GetInt32(reader.GetOrdinal("MenuItemID")),
                                    Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
                                    UnitSnapshotPrice = reader.GetDecimal(reader.GetOrdinal("UnitSnapshotPrice")),
                                    CustomizationFlags = reader.IsDBNull(reader.GetOrdinal("CustomizationFlags")) ? null : reader.GetString(reader.GetOrdinal("CustomizationFlags")),
                                    ItemName = reader.GetString(reader.GetOrdinal("ItemName"))
                                });
                            }
                        }
                    }
                }
            }
            return order;
        }
    }
}
