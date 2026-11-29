using Composta.Models;

namespace Composta.UITests
{
    public class UserSessionTests : DatabaseTest
    {
        public UserSessionTests(DatabaseFixture db) : base(db)
        {
        }

        [SkippableFact]
        public void TwoUsers_OnlySeeTheirOwnBatches()
        {
            RequireDatabase();

            AppData.Login(DatabaseFixture.NabilId);
            List<CompostBatch> nabilBatches = AppData.CurrentUser.Batches;

            AppData.Login(DatabaseFixture.DemoUserId);
            List<CompostBatch> demoBatches = AppData.CurrentUser.Batches;

            Assert.Equal(4, nabilBatches.Count);
            Assert.Single(demoBatches);
            Assert.All(nabilBatches, b => Assert.Equal(DatabaseFixture.NabilId, b.UserId));
            Assert.All(demoBatches, b => Assert.Equal(DatabaseFixture.DemoUserId, b.UserId));
            Assert.Empty(nabilBatches.Select(b => b.Id).Intersect(demoBatches.Select(b => b.Id)));
        }

        [SkippableFact]
        public void Load_WithoutLogin_IsRejected_AndReloadKeepsActiveUser()
        {
            RequireDatabase();

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(AppData.Load);
            Assert.Contains("Silakan masuk", error.Message);
            Assert.False(AppData.IsLoggedIn);

            AppData.Login(DatabaseFixture.DemoUserId);
            AppData.Load();
            Assert.Equal(DatabaseFixture.DemoUserId, AppData.CurrentUser.Id);
        }

        [SkippableFact]
        public void Logout_ClearsActiveUser()
        {
            RequireDatabase();

            AppData.Login(DatabaseFixture.NabilId);
            AppData.Logout();

            Assert.False(AppData.IsLoggedIn);
            Assert.Empty(AppData.CurrentUser.Batches);
        }

        [SkippableFact]
        public void LoginWithPassword_DemoAccounts_LoadOwnData()
        {
            RequireDatabase();

            AppData.LoginWithPassword("  NABIL@composta.id ", "composta123");
            Assert.Equal(DatabaseFixture.NabilId, AppData.CurrentUser.Id);
            Assert.Equal(4, AppData.CurrentUser.Batches.Count);

            AppData.LoginWithPassword("demo@composta.id", "demo1234");
            Assert.Equal(DatabaseFixture.DemoUserId, AppData.CurrentUser.Id);
        }

        [SkippableTheory]
        [InlineData("nabil@composta.id", "salah1234")]
        [InlineData("nabil@composta.id", "")]
        [InlineData("tidak-ada@composta.id", "composta123")]
        public void LoginWithPassword_WrongCredentials_IsRejectedWithSameMessage(string email, string password)
        {
            RequireDatabase();

            UnauthorizedAccessException ex = Assert.Throws<UnauthorizedAccessException>(
                () => AppData.LoginWithPassword(email, password));

            Assert.Equal(AppData.InvalidCredentialsMessage, ex.Message);
            Assert.False(AppData.IsLoggedIn);
        }

        [SkippableFact]
        public void RegisterUser_StoresHashedPassword_ThatCanLogin()
        {
            RequireDatabase();

            User user = AppData.RegisterUser("  Gilbert  ", "  Gilbert@Composta.ID ", "rahasia123");
            AppData.LoginWithPassword("gilbert@composta.id", "rahasia123");

            Assert.Equal(user.Id, AppData.CurrentUser.Id);
            Assert.Equal("Gilbert", AppData.CurrentUser.Name);
            Assert.Equal("gilbert@composta.id", AppData.CurrentUser.Email);
            Assert.Empty(AppData.CurrentUser.Batches);
            Assert.Equal(3, Db.Count("SELECT COUNT(*) FROM users"));
            Assert.Equal(0, Db.Count("SELECT COUNT(*) FROM users WHERE password_hash LIKE '%rahasia123%'"));
            Assert.Equal(1, Db.Count("SELECT COUNT(*) FROM users WHERE email = 'gilbert@composta.id' AND password_hash LIKE 'pbkdf2-sha256$%'"));
        }

        [SkippableFact]
        public void RegisterUser_RejectsDuplicateEmail_IgnoringCase()
        {
            RequireDatabase();

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
                () => AppData.RegisterUser("Nabil Lagi", "NABIL@composta.id", "rahasia123"));

            Assert.Contains("sudah terdaftar", ex.Message);
            Assert.Equal(2, Db.Count("SELECT COUNT(*) FROM users"));
        }

        [SkippableFact]
        public void RegisterUser_RejectsInvalidInput()
        {
            RequireDatabase();

            Assert.Throws<ArgumentException>(() => AppData.RegisterUser("", "a@b.com", "rahasia123"));
            Assert.Throws<ArgumentException>(() => AppData.RegisterUser("Nama", "bukan-email", "rahasia123"));
            Assert.Throws<ArgumentException>(() => AppData.RegisterUser("Nama", "a@b.com", "pendek"));
            Assert.Equal(2, Db.Count("SELECT COUNT(*) FROM users"));
        }

        [SkippableFact]
        public void Login_UnknownUser_IsRejected()
        {
            RequireDatabase();

            Assert.Throws<InvalidOperationException>(() => AppData.Login("tidak-ada"));
            Assert.False(AppData.IsLoggedIn);
        }
    }
}
