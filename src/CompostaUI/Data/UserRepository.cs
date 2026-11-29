using Composta.Models;
using Npgsql;

namespace Composta.Data
{
    public class UserRepository : PostgresRepository<User>
    {
        public UserRepository(string connstring) : base(connstring)
        {
        }

        public User? GetById(string id)
        {
            return ExecuteSelect("SELECT * FROM st_select_user_by_id(:_id)",
                p => p.AddWithValue("_id", id)).FirstOrDefault();
        }

        public User? GetCurrent()
        {
            return ExecuteSelect("SELECT * FROM st_select_user_by_id(:_id)",
                p => p.AddWithValue("_id", NpgsqlTypes.NpgsqlDbType.Varchar, DBNull.Value)).FirstOrDefault();
        }

        public string? Login(string email, string password)
        {
            using NpgsqlConnection conn = OpenConnection();
            using NpgsqlCommand cmd = new NpgsqlCommand("SELECT st_login(:_email, :_password)", conn);
            cmd.Parameters.AddWithValue("_email", email);
            cmd.Parameters.AddWithValue("_password", password);
            return cmd.ExecuteScalar() as string;
        }

        public void Logout()
        {
            ExecuteFunction("SELECT st_logout()", p => { });
        }

        public void Add(User user, string password)
        {
            ArgumentNullException.ThrowIfNull(user);
            ArgumentException.ThrowIfNullOrEmpty(password);

            EnsureSuccess(ExecuteFunction("SELECT st_insert_user(:_id, :_name, :_email, :_password, :_joined_at)",
                p =>
                {
                    p.AddWithValue("_id", user.Id);
                    p.AddWithValue("_name", user.Name);
                    p.AddWithValue("_email", user.Email);
                    p.AddWithValue("_password", password);
                    p.AddWithValue("_joined_at", user.JoinedAt);
                }), "Gagal menambahkan user ke database.");
        }

        protected override User MapRow(NpgsqlDataReader rd)
        {
            User user = new User((string)rd["name"], (string)rd["email"]);
            user.Id = (string)rd["id"];
            user.JoinedAt = (DateTime)rd["joined_at"];
            return user;
        }
    }
}
