using Microsoft.Data.Sqlite;
using System.IO;
using System.Collections.Generic;
using System;
using FitnessSalesApp.Models;

namespace FitnessSalesApp.Data
{

    public class DatabaseHelper
    {
        private const string DbFileName = "fitness_sales.db";
        private readonly string _connectionString;
        private static readonly string AppDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FitnessSalesApp");

        public DatabaseHelper()
        {
            // Ensure the AppData directory exists
            if (!Directory.Exists(AppDataPath))
            {
                Directory.CreateDirectory(AppDataPath);
            }

            string dbPath = Path.Combine(AppDataPath, DbFileName);
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();

                string createProductsTable = @"
                CREATE TABLE IF NOT EXISTS Products (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Price DECIMAL
                );";

                // Updated Schema for new installs
                string createSalesTable = @"
                CREATE TABLE IF NOT EXISTS Sales (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProductId INTEGER,
                    ProductName TEXT,
                    Quantity INTEGER,
                    Date TIMESTAMP,
                    IsPaidLater INTEGER,
                    ClientName TEXT,
                    TotalPrice DECIMAL
                );";

                string createNotesTable = @"
                CREATE TABLE IF NOT EXISTS Notes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Date TIMESTAMP,
                    Content TEXT
                );";

                using (var command = new SqliteCommand(createProductsTable, connection)) command.ExecuteNonQuery();
                using (var command = new SqliteCommand(createSalesTable, connection)) command.ExecuteNonQuery();
                using (var command = new SqliteCommand(createNotesTable, connection)) command.ExecuteNonQuery();

                // MIGRATION: Check if columns exist and add them if not
                EnsureColumnExists(connection, "Sales", "ClientName", "TEXT");
                EnsureColumnExists(connection, "Sales", "TotalPrice", "DECIMAL");

                // Seed Products / Update Prices
                SeedOrUpdateProducts(connection);
            }
        }

        private static void EnsureColumnExists(SqliteConnection connection, string table, string column, string type)
        {
            try
            {
                // Simple hacky check: Try to query it. If fails, alter table.
                // Or better: PRAGMA table_info. Let's do the Try-Select approach as it's robust enough for single user app.
                // OR just run exception safe ALTER TABLE. SQLite doesn't support IF NOT EXISTS in ADD COLUMN directly in all versions?
                // Actually, querying PRAGMA is safer.

                bool exists = false;
                using (var cmd = new SqliteCommand($"PRAGMA table_info({table})", connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (reader["name"].ToString() == column)
                        {
                            exists = true;
                            break;
                        }
                    }
                }

                if (!exists)
                {
                    using (var cmd = new SqliteCommand($"ALTER TABLE {table} ADD COLUMN {column} {type}", connection))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { } // Ignore if fails, risky but keeping simple
        }

        private static void SeedOrUpdateProducts(SqliteConnection connection)
        {
            // Name -> Price mapping
            var products = new Dictionary<string, decimal>
        {
            { "Frape", 150 },
            { "Protein", 100 },
            { "Large Water", 40 },
            { "Small Water", 30 },
            { "Preworkout", 100 }
        };

            foreach (var p in products)
            {
                // Upsert: Try Insert, Update if Name exists? 
                // We check if exists first.
                string check = "SELECT COUNT(*) FROM Products WHERE Name = @Name";
                long count;
                using (var cmdCheck = new SqliteCommand(check, connection))
                {
                    cmdCheck.Parameters.AddWithValue("@Name", p.Key);
                    count = (long)cmdCheck.ExecuteScalar();
                }

                if (count == 0)
                {
                    string insert = "INSERT INTO Products (Name, Price) VALUES (@Name, @Price)";
                    using (var cmd = new SqliteCommand(insert, connection))
                    {
                        cmd.Parameters.AddWithValue("@Name", p.Key);
                        cmd.Parameters.AddWithValue("@Price", p.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    // Ensure price is correct (Update)
                    string update = "UPDATE Products SET Price = @Price WHERE Name = @Name";
                    using (var cmd = new SqliteCommand(update, connection))
                    {
                        cmd.Parameters.AddWithValue("@Name", p.Key);
                        cmd.Parameters.AddWithValue("@Price", p.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public List<Product> GetProducts()
        {
            var list = new List<Product>();
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                string sql = "SELECT * FROM Products";
                using (var command = new SqliteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Product
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"]?.ToString() ?? string.Empty,
                            Price = Convert.ToDecimal(reader["Price"])
                        });
                    }
                    return list;
                }
            }
        }


        public void SaveSale(Sale sale)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                string sql = @"
                INSERT INTO Sales (ProductId, ProductName, Quantity, Date, IsPaidLater, ClientName, TotalPrice) 
                VALUES (@ProductId, @ProductName, @Quantity, @Date, @IsPaidLater, @ClientName, @TotalPrice)";

                using (var command = new SqliteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ProductId", sale.ProductId);
                    command.Parameters.AddWithValue("@ProductName", sale.ProductName);
                    command.Parameters.AddWithValue("@Quantity", sale.Quantity);
                    command.Parameters.AddWithValue("@Date", sale.Date);
                    command.Parameters.AddWithValue("@IsPaidLater", sale.IsPaidLater ? 1 : 0);
                    command.Parameters.AddWithValue("@ClientName", sale.ClientName ?? string.Empty);
                    command.Parameters.AddWithValue("@TotalPrice", sale.TotalPrice);
                    command.ExecuteNonQuery();
                }
            }
        }

        public string GetNoteForDate(DateTime date)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                string sql = "SELECT Content FROM Notes WHERE Date = @Date LIMIT 1";
                using (var command = new SqliteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Date", date.Date);
                    var result = command.ExecuteScalar();
                    return result != null ? result.ToString() ?? string.Empty : string.Empty;
                }
            }
        }


        public void SaveNote(DateTime date, string content)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                string check = "SELECT Id FROM Notes WHERE Date = @Date";
                long id = 0;
                using (var command = new SqliteCommand(check, connection))
                {
                    command.Parameters.AddWithValue("@Date", date.Date);
                    var result = command.ExecuteScalar();
                    if (result != null) id = (long)result;
                }

                if (id == 0)
                {
                    string insert = "INSERT INTO Notes (Date, Content) VALUES (@Date, @Content)";
                    using (var command = new SqliteCommand(insert, connection))
                    {
                        command.Parameters.AddWithValue("@Date", date.Date);
                        command.Parameters.AddWithValue("@Content", content);
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    string update = "UPDATE Notes SET Content = @Content WHERE Id = @Id";
                    using (var command = new SqliteCommand(update, connection))
                    {
                        command.Parameters.AddWithValue("@Content", content);
                        command.Parameters.AddWithValue("@Id", id);
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        public List<Sale> GetSales(DateTime date)
        {
            var list = new List<Sale>();
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                string sql = "SELECT * FROM Sales WHERE Date >= @Start AND Date < @End";
                using (var command = new SqliteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Start", date.Date);
                    command.Parameters.AddWithValue("@End", date.Date.AddDays(1));
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var sale = new Sale
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                ProductId = Convert.ToInt32(reader["ProductId"]),
                                ProductName = reader["ProductName"]?.ToString() ?? string.Empty,
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                Date = Convert.ToDateTime(reader["Date"]),
                                IsPaidLater = Convert.ToInt32(reader["IsPaidLater"]) == 1
                            };

                            // Handle optional/new fields
                            if (reader["ClientName"] != DBNull.Value)
                                sale.ClientName = reader["ClientName"]?.ToString() ?? string.Empty;

                            if (reader["TotalPrice"] != DBNull.Value)
                                sale.TotalPrice = Convert.ToDecimal(reader["TotalPrice"]);

                            list.Add(sale);
                        }
                        return list;
                    }
                }
            }
        }
    }
}
