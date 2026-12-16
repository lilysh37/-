using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace Kipia
{
    public static class Db
    {
        // Строка подключения из App.config
        private static readonly string ConnectionString =
            ConfigurationManager.ConnectionStrings["Kipia.Properties.Settings.ConnectionString"].ConnectionString;

        // SELECT-запрос, возвращает DataTable
        public static DataTable Table(string sql, params object[] parameters)
        {
            var table = new DataTable();
            using (var conn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                AddParameters(cmd, parameters);
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
            }
            return table;
        }

        // INSERT / UPDATE / DELETE
        public static int Execute(string sql, params object[] parameters)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand(sql, conn))
                {
                    AddParameters(cmd, parameters);
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        // Несколько операций в одной транзакции (для оформления заявки)
        public static void ExecuteInTransaction(Action<SqlConnection, SqlTransaction> work)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        work(conn, tx);
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        // Пары "имя", значение, "имя", значение ...
        private static void AddParameters(SqlCommand cmd, object[] parameters)
        {
            if (parameters == null) return;
            for (int i = 0; i < parameters.Length; i += 2)
            {
                cmd.Parameters.AddWithValue((string)parameters[i], parameters[i + 1] ?? DBNull.Value);
            }
        }
    }
}