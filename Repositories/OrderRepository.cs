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
                            VALUES (@OrderTimestamp, @TotalAmount, @CurrentState, @EstimatedWaitTime);";

                        using (var orderCommand = new SqlCommand(insertOrderQuery, connection, transaction))
                        {
                            orderCommand.Parameters.AddWithValue("@OrderTimestamp", newOrder.OrderTimestamp == default ? DateTime.UtcNow : newOrder.OrderTimestamp);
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
    }
}
