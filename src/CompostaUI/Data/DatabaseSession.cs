namespace Composta.Data
{
    public static class DatabaseSession
    {
        public const string SettingName = "composta.session";

        public static string? Token { get; set; }
    }
}
