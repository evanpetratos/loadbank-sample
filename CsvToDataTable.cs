using System;
using System.Data;
using System.IO;

namespace Infintium_Service.LoadBankLayer
{
    public class CsvToDataTable
    {
        public static DataTable ConvertCsvToDataTable(string filePath)
        {
            DataTable dtData = new();

            try
            {
                //reading all the lines(rows) from the file.
                string[] rows = File.ReadAllLines(filePath);

                string[]? rowValues = null;
                DataRow dr = dtData.NewRow();

                //Creating columns
                if (rows.Length > 0)
                {
                    foreach (string columnName in rows[0].Split(','))
                        dtData.Columns.Add(columnName);
                }

                //Creating row for each line.(except the first line, which contain column names)
                for (int row = 1; row < rows.Length; row++)
                {
                    rowValues = rows[row].Split(',');
                    dr = dtData.NewRow();
                    dr.ItemArray = rowValues;
                    dtData.Rows.Add(dr);
                }

                return dtData;
            }
            catch { return dtData; }
        }

        public static void ShowData(DataTable dtData)
        {
            if (dtData != null && dtData.Rows.Count > 0)
            {
                foreach (DataColumn dc in dtData.Columns)
                {
                    Console.Write(dc.ColumnName + " ");
                }
                Console.WriteLine("\n-----------------------------------------------");

                foreach (DataRow dr in dtData.Rows)
                {
                    foreach (var item in dr.ItemArray)
                    {
                        Console.Write(item?.ToString() + "      ");
                    }
                    Console.Write("\n");
                }
                Console.ReadKey();
            }
        }
    }
}
