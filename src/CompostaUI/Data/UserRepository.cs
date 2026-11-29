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

        public User? GetByEmail(string email)
        {
            return ExecuteSelect("SELECT * FROM st_select_user_by_email(:_email)",
                p => p.AddWithValue("_email", email)).FirstOrDefault();
        }

        public string? GetPasswordHash(string email)
        {
            using NpgsqlConnection conn = OpenConnection();
            using NpgsqlCommand cmd = new NpgsqlCommand("SELECT st_select_password_hash(:_email)", conn);
            cmd.Parameters.AddWithValue("_email", email);
            object? result = cmd.ExecuteScalar();
            return result as string;
        }

        public void Add(User user, string passwordHash)
        {
            ArgumentNullException.ThrowIfNull(user);
            ArgumentException.ThrowIfNullOrEmpty(passwordHash);

            EnsureSuccess(ExecuteFunction("SELECT st_insert_user(:_id, :_name, :_email, :_password_hash, :_joined_at)",
                p =>
                {
                    p.AddWithValue("_id", user.Id);
                    p.AddWithValue("_name", user.Name);
                    p.AddWithValue("_email", user.Email);
                    p.AddWithValue("_password_hash", passwordHash);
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
