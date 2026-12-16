namespace SchoolGether.Api.Learning;

public static class LearningFileLocation
{
    public static void Configure(IConfiguration configuration, string contentRoot, string? webRoot)
    {
        if (!configuration.GetValue<bool>("LearningFiles:Enabled")) return;
        var fileRoot = configuration["LearningFiles:Root"];
        // Explicit hosting option; the default remains disabled and requires a private location.
        if (string.IsNullOrWhiteSpace(fileRoot) && configuration.GetValue<bool>("LearningFiles:UseHostingPrivateFolder"))
            configuration["LearningFiles:Root"] = fileRoot = Path.GetFullPath(Path.Combine(contentRoot, "..", "private", "learning-files"));
        if (string.IsNullOrWhiteSpace(fileRoot) || !Path.IsPathFullyQualified(fileRoot))
            throw new InvalidOperationException("LearningFiles:Root exige uma pasta privada absoluta.");
        var privateRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fileRoot));
        var applicationRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(contentRoot));
        var publicRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(webRoot ?? Path.Combine(contentRoot, "wwwroot")));
        if (Inside(privateRoot, publicRoot) || Inside(privateRoot, applicationRoot) || privateRoot == Path.GetPathRoot(privateRoot))
            throw new InvalidOperationException("LearningFiles:Root deve ficar fora da aplicação e da raiz pública e não pode ser a raiz do volume.");
    }

    private static bool Inside(string path, string root) => path.Equals(root, StringComparison.OrdinalIgnoreCase) || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
