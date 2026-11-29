using Npgsql;

namespace Composta.Data
{
    public abstract class PostgresRepository<T> where T : class
    {
        private readonly string _connstring;

        protected PostgresRepository(string connstring)
        {
            if (string.IsNullOrWhiteSpace(connstring))
            {
                throw new ArgumentException("Connection string tidak boleh kosong.", nameof(connstring));
            }

            _connstring = connstring;
        }

        protected abstract T MapRow(NpgsqlDataReader rd);

        protected NpgsqlConnection OpenConnection()
        {
            NpgsqlConnection conn = new NpgsqlConnection(_connstring);
            conn.Open();

            string? token = DatabaseSession.Token;
            if (!string.IsNullOrEmpty(token))
            {
                using NpgsqlCommand cmd = new NpgsqlCommand("SELECT set_config(:_name, :_token, FALSE)", conn);
                cmd.Parameters.AddWithValue("_name", DatabaseSession.SettingName);
                cmd.Parameters.AddWithValue("_token", token);
                cmd.ExecuteNonQuery();
            }

            return conn;
        }

        protected List<T> ExecuteSelect(string sql, Action<NpgsqlParameterCollection>? addParameters = null)
        {
            using NpgsqlConnection conn = OpenConnection();
            return ExecuteSelect(conn, sql, MapRow, addParameters);
        }

        protected static List<TResult> ExecuteSelect<TResult>(NpgsqlConnection conn, string sql,
            Func<NpgsqlDataReader, TResult> map, Action<NpgsqlParameterCollection>? addParameters = null)
        {
            using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
            addParameters?.Invoke(cmd.Parameters);

            List<TResult> result = new List<TResult>();
            using NpgsqlDataReader rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                result.Add(map(rd));
            }

            return result;
        }

        protected int ExecuteFunction(string sql, Action<NpgsqlParameterCollection> addParameters)
        {
            using NpgsqlConnection conn = OpenConnection();
            return ExecuteFunction(conn, null, sql, addParameters);
        }

        protected static int ExecuteFunction(NpgsqlConnection conn, NpgsqlTransaction? tx, string sql,
            Action<NpgsqlParameterCollection> addParameters)
        {
            using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn, tx);
            addParameters(cmd.Parameters);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        protected static void EnsureSuccess(int result, string message)
        {
            if (result != 1)
            {
                throw new InvalidOperationException(message);
            }
        }

        protected static object DbValue(object? value)
        {
            return value ?? DBNull.Value;
        }
    }
}
