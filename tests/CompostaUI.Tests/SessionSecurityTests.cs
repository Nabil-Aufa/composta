using Composta.Data;
using Composta.Models;
using Npgsql;

namespace Composta.UITests
{
    public class SessionSecurityTests : DatabaseTest
    {
        private const string ClientRole = "composta_client_test";
        private const string NabilBatchId = "b8d0e6f2-4a1b-4c2d-9e3f-000000000003";
        private const string DemoBatchId = "b8d0e6f2-4a1b-4c2d-9e3f-000000000004";
        private const string NabilScheduleId = "d2f4b6c8-3e5a-4b7c-9d1e-000000000001";

        public SessionSecurityTests(DatabaseFixture db) : base(db)
        {
        }

        [SkippableFact]
        public void ClientWithoutToken_IsRejected()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();

            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_batches(NULL)")));
            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_user_by_id('" + DatabaseFixture.NabilId + "')")));
            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_badges_by_user('" + DatabaseFixture.NabilId + "')")));
        }

        [SkippableFact]
        public void ClientToken_CannotReadOrChangeOtherUsersData()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();
            UseToken(conn, Login(conn, "demo@composta.id", "demo1234"));

            Assert.Equal(1L, Scalar(conn, "SELECT COUNT(*) FROM st_select_batches('" + DatabaseFixture.NabilId + "')"));
            Assert.Equal(DatabaseFixture.DemoUserId, Scalar(conn, "SELECT id FROM st_select_user_by_id('" + DatabaseFixture.NabilId + "')"));
            Assert.Equal(0L, Scalar(conn, "SELECT COUNT(*) FROM st_select_waste_items('" + NabilBatchId + "')"));
            Assert.Equal(0L, Scalar(conn, "SELECT COUNT(*) FROM st_select_schedules_by_batch('b8d0e6f2-4a1b-4c2d-9e3f-000000000002')"));
            Assert.Equal(0, Scalar(conn, "SELECT st_delete_batch('" + NabilBatchId + "', '" + DatabaseFixture.NabilId + "')"));
            Assert.Equal(0, Scalar(conn, "SELECT st_complete_schedule('" + NabilScheduleId + "', '" + DatabaseFixture.NabilId + "')"));
            Assert.Equal(0, Scalar(conn,
                "SELECT st_insert_waste_item('x1', '" + NabilBatchId + "', NULL, 'compostable', 'Sisipan', 1, NOW()::timestamp, 'Green', 50, NULL)"));
            Assert.Equal(1, Scalar(conn,
                "SELECT st_insert_batch('x2', '" + DatabaseFixture.NabilId + "', NOW()::timestamp, 'Active', 0, NOW()::timestamp)"));

            Assert.Equal(4, Db.Count("SELECT COUNT(*) FROM compost_batches WHERE user_id = '" + DatabaseFixture.NabilId + "'"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM waste_items WHERE id = 'x1'"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM maintenance_schedules WHERE id = '" + NabilScheduleId + "' AND is_completed"));
            Assert.Equal(1, Db.Count("SELECT COUNT(*) FROM compost_batches WHERE id = 'x2' AND user_id = '" + DatabaseFixture.DemoUserId + "'"));
        }

        [SkippableFact]
        public void ClientToken_CanManageOwnData()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();
            UseToken(conn, Login(conn, "demo@composta.id", "demo1234"));

            Assert.Equal(1, Scalar(conn,
                "SELECT st_insert_waste_item('x3', '" + DemoBatchId + "', NULL, 'compostable', 'Daun', 2, NOW()::timestamp, 'Brown', 40, NULL)"));
            Assert.Equal(1, Scalar(conn, "SELECT st_delete_batch('" + DemoBatchId + "', NULL)"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM compost_batches WHERE id = '" + DemoBatchId + "'"));
        }

        [SkippableFact]
        public void ClientCannotReadTablesOrPasswordHashes()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();

            Assert.Equal("42501", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM users")));
            Assert.Equal("42501", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM sessions")));
            Assert.Equal("42883", SqlState(() => Scalar(conn, "SELECT st_select_password_hash('nabil@composta.id')")));
            Assert.Equal(2, Db.Count("SELECT COUNT(*) FROM users WHERE password_hash LIKE '$2a$10$%'"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM users WHERE password_hash LIKE '%composta123%'"));
        }

        [SkippableFact]
        public void FakeExpiredOrLoggedOutToken_IsRejected()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();

            UseToken(conn, new string('a', 64));
            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_batches(NULL)")));

            string token = Login(conn, "demo@composta.id", "demo1234");
            UseToken(conn, token);
            Assert.Equal(1, Scalar(conn, "SELECT st_logout()"));
            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_batches(NULL)")));

            UseToken(conn, Login(conn, "demo@composta.id", "demo1234"));
            Db.Count("WITH x AS (UPDATE sessions SET expires_at = NOW() - INTERVAL '1 minute' RETURNING 1) SELECT COUNT(*) FROM x");
            Assert.Equal("28000", SqlState(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_batches(NULL)")));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM sessions WHERE token_hash = '" + token + "'"));
        }

        [SkippableFact]
        public void FiveWrongPasswords_LockAccountEvenForCorrectPassword()
        {
            RequireDatabase();
            CreateUser("kunci@composta.id", "rahasia123");
            using NpgsqlConnection conn = OpenClient();

            for (int i = 0; i < 4; i++)
            {
                Assert.Null(Login(conn, "kunci@composta.id", "salah1234"));
            }
            Assert.Equal(4, Db.Count("SELECT failed_logins FROM users WHERE email = 'kunci@composta.id'"));
            Assert.Null(Login(conn, "kunci@composta.id", "salah1234"));

            PostgresException locked = Assert.Throws<PostgresException>(() => Login(conn, "kunci@composta.id", "rahasia123"));
            Assert.Equal("28000", locked.SqlState);
            Assert.Contains("dikunci", locked.MessageText);

            Db.Count("WITH x AS (UPDATE users SET locked_until = NOW() - INTERVAL '1 minute' RETURNING 1) SELECT COUNT(*) FROM x");
            Assert.NotNull(Login(conn, "kunci@composta.id", "rahasia123"));
            Assert.Equal(0, Db.Count("SELECT failed_logins FROM users WHERE email = 'kunci@composta.id'"));
        }

        [SkippableFact]
        public void DemoAccounts_AreNeverLocked()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();

            for (int i = 0; i < 10; i++)
            {
                Assert.Null(Login(conn, "nabil@composta.id", "salah1234"));
            }

            Assert.Equal(0, Db.Count("SELECT failed_logins FROM users WHERE id = '" + DatabaseFixture.NabilId + "'"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM users WHERE locked_until IS NOT NULL"));
            Assert.NotNull(Login(conn, "nabil@composta.id", "composta123"));
            Assert.Equal(2, Db.Count("SELECT COUNT(*) FROM users WHERE is_demo"));
        }

        [SkippableFact]
        public void AppLogin_UsesTokenSoOwnerConnectionIsAlsoScopedUntilLogout()
        {
            RequireDatabase();

            AppData.LoginWithPassword("demo@composta.id", "demo1234");
            Assert.NotNull(DatabaseSession.Token);
            Assert.Equal(1, Db.Count("SELECT COUNT(*) FROM sessions"));

            List<CompostBatch> batches = new CompostBatchRepository(Db.Connstring).GetByUser(DatabaseFixture.NabilId);
            Assert.All(batches, b => Assert.Equal(DatabaseFixture.DemoUserId, b.UserId));

            AppData.Logout();
            Assert.Null(DatabaseSession.Token);
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM sessions"));
            Assert.Equal(4, new CompostBatchRepository(Db.Connstring).GetByUser(DatabaseFixture.NabilId).Count);
        }

        [SkippableFact]
        public void AppLogin_LockedAccount_ShowsLockMessage()
        {
            RequireDatabase();
            AppData.RegisterUser("Kunci", "kunci@composta.id", "rahasia123");
            for (int i = 0; i < 5; i++)
            {
                Assert.Throws<UnauthorizedAccessException>(() => AppData.LoginWithPassword("kunci@composta.id", "salah1234"));
            }

            UnauthorizedAccessException ex = Assert.Throws<UnauthorizedAccessException>(
                () => AppData.LoginWithPassword("kunci@composta.id", "rahasia123"));

            Assert.Contains("dikunci", ex.Message);
            Assert.False(AppData.IsLoggedIn);
            Assert.Null(DatabaseSession.Token);
        }

        [SkippableFact]
        public void ExpiredSession_IsShownAsPlainMessage()
        {
            RequireDatabase();
            using NpgsqlConnection conn = OpenClient();

            PostgresException ex = Assert.Throws<PostgresException>(() => Scalar(conn, "SELECT COUNT(*) FROM st_select_batches(NULL)"));

            Assert.Equal("Sesi tidak valid atau sudah berakhir. Silakan masuk kembali.",
                Composta.Services.DatabaseErrorMessage.From(ex, "composta_test@localhost"));
        }

        private void CreateUser(string email, string password)
        {
            Db.Count("SELECT st_insert_user('" + Guid.NewGuid() + "', 'Uji', '" + email + "', '" + password + "', NOW()::timestamp)");
        }

        private NpgsqlConnection OpenClient()
        {
            Db.Count("WITH x AS (SELECT 1) SELECT COUNT(*) FROM x; " +
                "DO $$ BEGIN IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '" + ClientRole + "') THEN " +
                "CREATE ROLE " + ClientRole + " LOGIN PASSWORD '" + ClientRole + "'; END IF; END $$; " +
                "GRANT USAGE ON SCHEMA public TO " + ClientRole + "; " +
                "GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO " + ClientRole + "; SELECT 1");
            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(Db.Connstring)
            {
                Username = ClientRole,
                Password = ClientRole,
                Pooling = false
            };
            NpgsqlConnection conn = new NpgsqlConnection(builder.ConnectionString);
            conn.Open();
            return conn;
        }

        private static string? Login(NpgsqlConnection conn, string email, string password)
        {
            using NpgsqlCommand cmd = new NpgsqlCommand("SELECT st_login(:_email, :_password)", conn);
            cmd.Parameters.AddWithValue("_email", email);
            cmd.Parameters.AddWithValue("_password", password);
            return cmd.ExecuteScalar() as string;
        }

        private static void UseToken(NpgsqlConnection conn, string? token)
        {
            Assert.NotNull(token);
            using NpgsqlCommand cmd = new NpgsqlCommand("SELECT set_config('composta.session', :_token, FALSE)", conn);
            cmd.Parameters.AddWithValue("_token", token!);
            cmd.ExecuteNonQuery();
        }

        private static object? Scalar(NpgsqlConnection conn, string sql)
        {
            using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
            return cmd.ExecuteScalar();
        }

        private static string SqlState(Func<object?> action)
        {
            return Assert.Throws<PostgresException>(() => action()).SqlState;
        }
    }
}
