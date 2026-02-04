namespace SteadyPay.App.Services;

public static class AppPaths
{
    public static string GetAppDataDirectory()
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(baseDir, "SteadyPay");
    }

    public static string GetProfilesJsonPath()
    {
        return Path.Combine(GetAppDataDirectory(), "profiles.json");
    }
}
