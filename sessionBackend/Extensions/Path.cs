public class SecurePaths
{
    private readonly List<string> starPaths = [];
    private readonly List<string> simplePaths = [];

    public SecurePaths(List<string> paths)
    {
        foreach (string path in paths)
        {
            if (path.Contains('*'))
                starPaths.Add(path);
            else
                simplePaths.Add(path);
        }
    }

    // Checks a provided list of patterns against the current request path
    private bool isSecurePath(HttpContext context, List<string> paths)
    {
        if (paths == null || paths.Count == 0)
            return false;

        string requestPath = NormalizePath(context.Request.Path.Value ?? "/");
        foreach (string pattern in paths)
        {
            if (MatchesPattern(pattern, requestPath))
                return true;
        }
        return false;
    }

    // Checks against the internally stored paths (simple + wildcard)
    public bool IsSecurePath(HttpContext context)
    {
        var allPaths = simplePaths.Concat(starPaths).ToList();
        return isSecurePath(context, allPaths);
    }

    private static bool MatchesPattern(string pattern, string requestPath)
    {
        pattern = NormalizePath(pattern);
        requestPath = NormalizePath(requestPath);

        string[] patternSegments = pattern.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string[] requestSegments = requestPath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (patternSegments.Length != requestSegments.Length)
            return false;

        for (int i = 0; i < patternSegments.Length; i++)
        {
            if (patternSegments[i] == "*")
                continue; // matches any single segment
            if (!string.Equals(patternSegments[i], requestSegments[i], StringComparison.Ordinal))
                return false;
        }
        return true;
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return "/";
        if (!path.StartsWith('/'))
            path = "/" + path;
        if (path.Length > 1 && path.EndsWith('/'))
            path = path.TrimEnd('/');
        return path;
    }
}