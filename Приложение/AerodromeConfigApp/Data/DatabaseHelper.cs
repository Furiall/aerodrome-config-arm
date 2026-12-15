using System.Data;
using Microsoft.Data.SqlClient;
using System.Text.Json;

public class DatabaseHelper
{
    private readonly string _connStr;

    public DatabaseHelper()
    {
        try
        {
            var json = File.ReadAllText("appsettings.json");
            using var doc = JsonDocument.Parse(json);
            _connStr = doc.RootElement
                .GetProperty("ConnectionStrings")
                .GetProperty("AerodromeDB")
                .GetString();
        }
        catch (Exception)
        {
            throw new Exception("Не удалось прочитать файл конфигурации appsettings.json.");
        }
    }

    public DataTable Query(string sql, params SqlParameter[] parameters)
    {
        try
        {
            var dt = new DataTable();
            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            if (parameters != null) cmd.Parameters.AddRange(parameters);
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }
        catch (SqlException ex)
        {
            throw new Exception("Ошибка при работе с базой данных. Проверьте, что SQL Server запущен и база AerodromeConfigDB доступна.\n\nДетали: " + ex.Message);
        }
        catch (Exception ex)
        {
            throw new Exception("Не удалось подключиться к базе данных.\n\nДетали: " + ex.Message);
        }
    }

    public int Execute(string sql, params SqlParameter[] parameters)
    {
        try
        {
            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            if (parameters != null) cmd.Parameters.AddRange(parameters);
            conn.Open();
            return cmd.ExecuteNonQuery();
        }
        catch (SqlException ex)
        {
            throw new Exception("Ошибка при работе с базой данных. Проверьте, что SQL Server запущен и база AerodromeConfigDB доступна.\n\nДетали: " + ex.Message);
        }
        catch (Exception ex)
        {
            throw new Exception("Не удалось подключиться к базе данных.\n\nДетали: " + ex.Message);
        }
    }
    public SqlConnection GetConnection()
    {
        var conn = new SqlConnection(_connStr);
        conn.Open();
        return conn;
    }
}