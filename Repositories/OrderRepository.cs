using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using FORK.Models;

namespace FORK.Repositories
{
    public class OrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new ArgumentNullException(nameof(configuration), "Connection string is missing.");
        }

        public void PlaceOrder(Order newOrder, List<OrderDetail> orderDetails)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                // Start ACID transaction
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. INSERT the Order record and retrieve the new generated ID
                        string insertOrderQuery = @"
                            INSERT INTO Orders (OrderTimestamp, TotalAmount, CurrentState, EstimatedWaitTime)
                            OUTPUT INSERTED.OrderID
                            VALUES (GETDATE(), @TotalAmount, @CurrentState, @EstimatedWaitTime);";

                        using (var orderCommand = new SqlCommand(insertOrderQuery, connection, transaction))
                        {
                            orderCommand.Parameters.AddWithValue("@TotalAmount", newOrder.TotalAmount);
                            orderCommand.Parameters.AddWithValue("@CurrentState", string.IsNullOrEmpty(newOrder.CurrentState) ? "Pending" : newOrder.CurrentState);
                            orderCommand.Parameters.AddWithValue("@EstimatedWaitTime", (object)newOrder.EstimatedWaitTime ?? DBNull.Value);

                            // Retrieve the output inserted ID
                            int newOrderId = (int)orderCommand.ExecuteScalar();
                            newOrder.OrderID = newOrderId;
                        }

                        // Prepare queries for order details and stock deductions
                        string insertDetailQuery = @"
                            INSERT INTO OrderDetails (OrderID, MenuItemID, Quantity, UnitSnapshotPrice, CustomizationFlags) 
                            VALUES (@OrderID, @MenuItemID, @Quantity, @UnitSnapshotPrice, @CustomizationFlags);";

                        string updateStockQuery = @"
                            UPDATE MenuItems 
                            SET CurrentStockQuantity = CurrentStockQuantity - @Quantity 
                            WHERE MenuItemID = @MenuItemID;";

                        using (var detailCommand = new SqlCommand(insertDetailQuery, connection, transaction))
                        using (var stockCommand = new SqlCommand(updateStockQuery, connection, transaction))
                        {
                            // Add parameterized arguments explicitly once to be reused in the loop
                            detailCommand.Parameters.Add("@OrderID", System.Data.SqlDbType.Int);
                            detailCommand.Parameters.Add("@MenuItemID", System.Data.SqlDbType.Int);
                            detailCommand.Parameters.Add("@Quantity", System.Data.SqlDbType.Int);
                            detailCommand.Parameters.Add("@UnitSnapshotPrice", System.Data.SqlDbType.Decimal);
                            detailCommand.Parameters.Add("@CustomizationFlags", System.Data.SqlDbType.NVarChar, 255);

                            stockCommand.Parameters.Add("@Quantity", System.Data.SqlDbType.Int);
                            stockCommand.Parameters.Add("@MenuItemID", System.Data.SqlDbType.Int);

                            // 2. Loop through orderDetails
                            foreach (var detail in orderDetails)
                            {
                                detail.OrderID = newOrder.OrderID;

                                // a. INSERT the OrderDetail record
                                detailCommand.Parameters["@OrderID"].Value = detail.OrderID;
                                detailCommand.Parameters["@MenuItemID"].Value = detail.MenuItemID;
                                detailCommand.Parameters["@Quantity"].Value = detail.Quantity;
                                detailCommand.Parameters["@UnitSnapshotPrice"].Value = detail.UnitSnapshotPrice;
                                detailCommand.Parameters["@CustomizationFlags"].Value = (object)detail.CustomizationFlags ?? DBNull.Value;
                                
                                detailCommand.ExecuteNonQuery();

                                // b. UPDATE the MenuItems table to deduct the Quantity
                                stockCommand.Parameters["@Quantity"].Value = detail.Quantity;
                                stockCommand.Parameters["@MenuItemID"].Value = detail.MenuItemID;
                                
                                stockCommand.ExecuteNonQuery();
                            }
                        }

                        // 3. Commit the transaction if we succeed all operations
                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        // Rollback transaction if ANY step fails (including SQL constraint errors)
                        transaction.Rollback();
                        throw; 
                    }
                }
            }
        }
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

                            public int CalculateEstimatedWaitTime()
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
