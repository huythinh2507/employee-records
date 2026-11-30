namespace EmployeeRecords.Web.Configuration;

public sealed class SupabaseOptions
{
    public const string SectionName = "Supabase";

    public string Url { get; init; } = "";
    public string PublishableKey { get; init; } = "";

    public static SupabaseOptions Load(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<SupabaseOptions>() ?? new SupabaseOptions();
        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Supabase:Url must be an https URL. Set it in wwwroot/appsettings.json.");
        if (string.IsNullOrWhiteSpace(options.PublishableKey))
            throw new InvalidOperationException("Supabase:PublishableKey is missing. Set it in wwwroot/appsettings.json.");
        return options;
    }
}
