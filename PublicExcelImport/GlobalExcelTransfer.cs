using ExcelDataReader;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PublicExcelImport
{
    public class GlobalExcelTransfer
    {
        public static void Run(IConfiguration config)
        {
            Console.WriteLine("appSettings.json bulundu! İşlem gerçekleştiriliyor...");

            string CurrentConnection = config.GetSection("CurrentConnection").Value;
            string connectionString = config.GetConnectionString(CurrentConnection);
            string excelFilePath = config.GetSection("ExcelConfig")["FilePath"];
            string tableNamePrefix = config.GetSection("TableNamePrefix").Value;

            string defaultTableNamePrefix = tableNamePrefix;


            using (var stream = File.Open(excelFilePath, FileMode.Open, FileAccess.Read))
            using (var reader = ExcelReaderFactory.CreateReader(stream))
            {
                var result = reader.AsDataSet();
                int tableCount = result.Tables.Count;
                for (int i = 0; i < tableCount; i++)
                {
                    DataTable dataTable = result.Tables[i];
                    tableNamePrefix = defaultTableNamePrefix + (i + 1);
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();

                        int commandTimeout = 600; // Set the timeout value in seconds

                        // Construct CREATE TABLE query
                        string[] columnDefinitions = new string[dataTable.Columns.Count];
                        for (int col = 0; col < dataTable.Columns.Count; col++)
                        {
                            // Replace '*' character in column names
                            string columnName = "[" + dataTable.Rows[0][col].NullIF().Replace("*", "") + "]";
                            if (dataTable.Rows[0][col].NullIF() != "")
                            {
                                columnDefinitions[col] = ($"{columnName} nvarchar(max)");
                            }
                        }

                        string ifExistsDeleteSql = @$"
                                        IF OBJECT_ID('{tableNamePrefix}', 'U') IS NOT NULL
                                            DROP TABLE {tableNamePrefix};
                                        ";

                        using (SqlCommand dropTableCommand = new SqlCommand(ifExistsDeleteSql, connection))
                        {
                            try
                            {
                                dropTableCommand.ExecuteNonQuery();

                                Console.WriteLine("İçeride varolan " + tableNamePrefix + " tablosu silindi!");
                            }
                            catch { }
                        }

                        string createTableQuery = $"CREATE TABLE {tableNamePrefix} (" +
                            "LineId INT IDENTITY(1,1) PRIMARY KEY, " +
                            string.Join(", ", columnDefinitions) + ")";

                        using (SqlCommand createTableCommand = new SqlCommand(createTableQuery, connection))
                        {
                            createTableCommand.ExecuteNonQuery();

                            Console.WriteLine(tableNamePrefix + " tablosu yeniden oluşturuldu!");
                        }

                        // Prepare DataTable for bulk insert
                        DataTable bulkDataTable = new DataTable();
                        for (int col = 0; col < dataTable.Columns.Count; col++)
                        {
                            // Replace '*' character in column names for DataTable
                            bulkDataTable.Columns.Add(dataTable.Rows[0][col].ToString().Replace("*", ""));
                        }

                        // Fill the bulkDataTable
                        for (int row = 1; row < dataTable.Rows.Count; row++)
                        {
                            DataRow newRow = bulkDataTable.NewRow();
                            for (int col = 0; col < dataTable.Columns.Count; col++)
                            {
                                newRow[col] = dataTable.Rows[row][col].NullIF();
                            }
                            bulkDataTable.Rows.Add(newRow);
                        }

                        // Perform bulk insert using SqlBulkCopy
                        using (SqlBulkCopy bulkCopy = new SqlBulkCopy(connection))
                        {
                            bulkCopy.BulkCopyTimeout = commandTimeout;
                            bulkCopy.DestinationTableName = tableNamePrefix;

                            foreach (DataColumn column in bulkDataTable.Columns)
                            {
                                bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                            }

                            bulkCopy.WriteToServer(bulkDataTable);
                        }

                        Console.WriteLine((i + 1) + ". sayfa excelden alınıp " + tableNamePrefix + " tablosuna aktarıldı!");
                    }
                }
            }
        }
    }
}
