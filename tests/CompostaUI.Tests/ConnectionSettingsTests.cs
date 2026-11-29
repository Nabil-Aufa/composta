namespace Composta.UITests
{
    public class ConnectionSettingsTests : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "composta-conn-" + Guid.NewGuid());

        public ConnectionSettingsTests()
        {
            Directory.CreateDirectory(_directory);
        }

        private string FilePath => Path.Combine(_directory, AppData.ConnectionFileName);

        [Fact]
        public void EnvironmentVariable_HasHighestPriority()
        {
            File.WriteAllText(FilePath, "Host=cloud;Database=postgres");

            Assert.Equal("Host=env;Database=x", AppData.ResolveConnstring("  Host=env;Database=x ", FilePath));
        }

        [Fact]
        public void ConnectionFile_IsUsedWhenEnvironmentEmpty()
        {
            File.WriteAllText(FilePath, "Host=cloud;Database=postgres\n");

            Assert.Equal("Host=cloud;Database=postgres", AppData.ResolveConnstring("", FilePath));
            Assert.Equal("Host=cloud;Database=postgres", AppData.ResolveConnstring(null, FilePath));
        }

        [Fact]
        public void MissingOrEmptyFile_FallsBackToLocalDatabase()
        {
            Assert.Contains("Host=localhost", AppData.ResolveConnstring(null, FilePath));

            File.WriteAllText(FilePath, "   ");
            Assert.Contains("Host=localhost", AppData.ResolveConnstring(null, FilePath));
        }

        [Fact]
        public void WeatherKeyFile_IsReadWhenEnvironmentEmpty_AndMissingFileMeansNoKey()
        {
            string keyPath = Path.Combine(_directory, AppData.WeatherKeyFileName);
            Assert.Null(AppData.ReadSetting(null, keyPath));

            File.WriteAllText(keyPath, " abc123 \n");
            Assert.Equal("abc123", AppData.ReadSetting("", keyPath));
            Assert.Equal("dari-env", AppData.ReadSetting("dari-env", keyPath));
        }

        public void Dispose()
        {
            Directory.Delete(_directory, true);
        }
    }
}
