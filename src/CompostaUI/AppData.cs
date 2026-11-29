using Composta.Data;
using Composta.Enums;
using Composta.Interfaces;
using Composta.Models;
using Composta.Services;
using Npgsql;

namespace Composta
{
    public static class AppData
    {
        public const string Location = "Yogyakarta";
        public const string InvalidCredentialsMessage = "Email atau password salah.";

        private const string DefaultConnstring =
            "Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=composta";

        static AppData()
        {
            Connstring = ResolveConnstring(
                Environment.GetEnvironmentVariable("COMPOSTA_DB"),
                Path.Combine(AppContext.BaseDirectory, ConnectionFileName));

            UserRepository = new UserRepository(Connstring);
            CategoryRepository = new WasteCategoryRepository(Connstring);
            BatchRepository = new CompostBatchRepository(Connstring);
            ScheduleRepository = new MaintenanceScheduleRepository(Connstring);
            BadgeRepository = new BadgeRepository(Connstring);

            string? weatherKey = ReadSetting(
                Environment.GetEnvironmentVariable("COMPOSTA_WEATHER_KEY"),
                Path.Combine(AppContext.BaseDirectory, WeatherKeyFileName));
            WeatherService = CreateWeatherService(weatherKey);
            CarbonCalculator = new CarbonCalculatorService();
            Advisor = new CompostAdvisorService(WeatherService);

            CurrentUser = new User();
            IsLoggedIn = false;
            Categories = new List<WasteCategory>();
        }

        public const string ConnectionFileName = "composta-db.txt";
        public const string WeatherKeyFileName = "composta-weather.txt";

        public static string Connstring { get; }

        public static string ResolveConnstring(string? environmentValue, string connectionFilePath)
        {
            return ReadSetting(environmentValue, connectionFilePath) ?? DefaultConnstring;
        }

        public static string? ReadSetting(string? environmentValue, string settingFilePath)
        {
            if (!string.IsNullOrWhiteSpace(environmentValue))
            {
                return environmentValue.Trim();
            }

            if (File.Exists(settingFilePath))
            {
                string fileValue = File.ReadAllText(settingFilePath).Trim();
                if (fileValue.Length > 0)
                {
                    return fileValue;
                }
            }

            return null;
        }

        public static UserRepository UserRepository { get; }
        public static WasteCategoryRepository CategoryRepository { get; }
        public static CompostBatchRepository BatchRepository { get; }
        public static MaintenanceScheduleRepository ScheduleRepository { get; }
        public static BadgeRepository BadgeRepository { get; }

        public static IWeatherService WeatherService { get; private set; }
        public static ICarbonCalculator CarbonCalculator { get; }
        public static CompostAdvisorService Advisor { get; private set; }

        public static User CurrentUser { get; private set; }
        public static bool IsLoggedIn { get; private set; }
        public static List<WasteCategory> Categories { get; private set; }
        public static int CachedMaturityDays { get; private set; } = CompostAdvisorService.DefaultMaturityDays;
        public static bool HasRefreshedMaturityDays { get; private set; }

        public static string DatabaseInfo
        {
            get
            {
                NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(Connstring);
                return builder.Database + "@" + builder.Host + ":" + builder.Port;
            }
        }

        public static void Load()
        {
            if (!IsLoggedIn)
            {
                throw new InvalidOperationException("Belum ada pengguna yang masuk. Silakan masuk terlebih dahulu.");
            }

            Login(CurrentUser.Id);
        }

        public static User RegisterUser(string name, string email, string password)
        {
            string? error = UserValidator.Validate(name, email) ?? UserValidator.ValidatePassword(password, password);
            if (error != null)
            {
                throw new ArgumentException(error);
            }

            string normalizedEmail = UserValidator.NormalizeEmail(email);
            User user = new User(name.Trim(), normalizedEmail);
            try
            {
                UserRepository.Add(user, password);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                throw new InvalidOperationException("Email " + normalizedEmail + " sudah terdaftar.", ex);
            }

            return user;
        }

        public static void LoginWithPassword(string email, string password)
        {
            string normalizedEmail = UserValidator.NormalizeEmail(email ?? string.Empty);
            DatabaseSession.Token = null;

            string? token;
            try
            {
                token = UserRepository.Login(normalizedEmail, password ?? string.Empty);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InvalidAuthorizationSpecification)
            {
                throw new UnauthorizedAccessException(ex.MessageText, ex);
            }

            if (token == null)
            {
                throw new UnauthorizedAccessException(InvalidCredentialsMessage);
            }

            DatabaseSession.Token = token;
            try
            {
                User user = UserRepository.GetCurrent()
                    ?? throw new UnauthorizedAccessException(InvalidCredentialsMessage);
                Login(user.Id);
            }
            catch
            {
                DatabaseSession.Token = null;
                throw;
            }
        }

        public static void Login(string userId)
        {
            User user = UserRepository.GetById(userId)
                ?? throw new InvalidOperationException("User tidak ditemukan.");

            foreach (CompostBatch batch in BatchRepository.GetByUser(user.Id))
            {
                BatchStatus oldStatus = batch.Status;
                DateTime oldMaturityDate = batch.EstimatedMaturityDate;

                batch.Schedules = ScheduleRepository.GetByBatch(batch.Id);
                if (HasRefreshedMaturityDays)
                {
                    batch.RecalculateEstimatedMaturityDate(CachedMaturityDays);
                }
                batch.UpdateProgress();

                if (batch.Status != oldStatus || batch.EstimatedMaturityDate != oldMaturityDate)
                {
                    BatchRepository.Update(batch, user.Id);
                }

                user.AddBatch(batch);
            }

            Categories = CategoryRepository.GetAll();
            CurrentUser = user;
            IsLoggedIn = true;
        }

        public static int RefreshEstimatedMaturityDays()
        {
            CachedMaturityDays = Advisor.EstimateMaturityDays(Location);
            HasRefreshedMaturityDays = true;
            return CachedMaturityDays;
        }

        public static void Logout()
        {
            if (DatabaseSession.Token != null)
            {
                try
                {
                    UserRepository.Logout();
                }
                catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
                {
                }
                DatabaseSession.Token = null;
            }

            CurrentUser = new User();
            IsLoggedIn = false;
            CachedMaturityDays = CompostAdvisorService.DefaultMaturityDays;
            HasRefreshedMaturityDays = false;
        }

        public static void SetWeatherServiceForTesting(IWeatherService service)
        {
            WeatherService = service ?? throw new ArgumentNullException(nameof(service));
            Advisor = new CompostAdvisorService(WeatherService);
            CachedMaturityDays = CompostAdvisorService.DefaultMaturityDays;
            HasRefreshedMaturityDays = false;
        }

        public static IWeatherService CreateWeatherService(string? apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return new OfflineWeatherService();
            }
            return new CachedWeatherService(new OpenWeatherMapService(apiKey.Trim()));
        }

        public static void CreateBatchWithDefaultSchedules(CompostBatch batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            batch.GenerateDefaultSchedules();
            BatchRepository.Add(batch);
        }

        public static List<MaintenanceSchedule> CompleteSchedule(CompostBatch batch, MaintenanceSchedule schedule)
        {
            return BatchRepository.CompleteScheduleWithEarlier(batch, schedule, CurrentUser.Id);
        }

        public static List<MaintenanceSchedule> GetDueOrOverdueSchedules()
        {
            return ScheduleRepository.GetDueOrOverdueByUser(CurrentUser.Batches);
        }

        public static bool SaveRecommendationIfChanged(CompostRecommendation recommendation)
        {
            ArgumentNullException.ThrowIfNull(recommendation);

            CompostRecommendation? latest = ScheduleRepository.GetRecommendationsByBatch(recommendation.BatchId).FirstOrDefault();
            if (latest != null && latest.Message == recommendation.Message && latest.Priority == recommendation.Priority)
            {
                return false;
            }

            ScheduleRepository.AddRecommendation(recommendation, CurrentUser.Id);
            return true;
        }

        public static List<CompostRecommendation> GetBatchRecommendations(string batchId)
        {
            return ScheduleRepository.GetRecommendationsByBatch(batchId);
        }

        public static List<CO2eTimelinePoint> GetCO2eTimeline()
        {
            return BatchRepository.GetCO2eTimeline(CurrentUser.Id);
        }

        public static string GetBatchName(CompostBatch batch)
        {
            return "Batch " + (CurrentUser.Batches.IndexOf(batch) + 1);
        }

        public static List<UserBadgeStatus> GetUserBadges()
        {
            if (!IsLoggedIn)
            {
                return new List<UserBadgeStatus>();
            }
            return BadgeRepository.GetBadgesByUser(CurrentUser.Id);
        }

        public static List<Badge> CheckAndAwardBadges()
        {
            if (!IsLoggedIn)
            {
                return new List<Badge>();
            }
            return BadgeRepository.EvaluateAndAwardBadges(CurrentUser);
        }

        public static string GetStatusText(BatchStatus status)
        {
            switch (status)
            {
                case BatchStatus.Active:
                    return "Aktif";
                case BatchStatus.Curing:
                    return "Pematangan";
                case BatchStatus.Ready:
                    return "Siap Panen";
                default:
                    return "Sudah Dipanen";
            }
        }
    }
}
