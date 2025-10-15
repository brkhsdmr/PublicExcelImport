using System;
using System.Data;
using System.Data.SqlClient;
using ExcelDataReader;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Linq;

namespace PublicExcelImport
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

                GlobalExcelTransfer.Run(config);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Hata Alındı: " + ex.Message);
            }

            Console.ReadLine();
        }
    }

    public static class Extentions
    {
        public static string NullIF(this object obj)
        {
            if (obj == null)
                return "";
            else
                return obj.ToString().Trim();
        }
    }


}
