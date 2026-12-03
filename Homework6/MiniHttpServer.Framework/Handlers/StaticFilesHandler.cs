using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.Handlers;

public class StaticFilesHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        FileStream? file;
        try
        {
            Uri url = context.Request.Url!;
            string? path = FindFile(url.AbsolutePath, out bool needsSlash);
            if (path is not null && needsSlash)
            {
                using HttpListenerResponse redirect = context.Response;
                redirect.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
                redirect.Redirect(url.AbsolutePath + "/" + url.Query);
                return;
            }
            file = path is null ? null : File.OpenRead(path);
        }
        catch (FileNotFoundException)
        {
            file = null;
        }
        catch (DirectoryNotFoundException)
        {
            file = null;
        }

        if (file is null)
        {
            await HandleNextAsync(context);
            return;
        }

        using (file)
        {
            using HttpListenerResponse response = context.Response;
            response.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
            response.StatusCode = (int)HttpStatusCode.OK;
            response.ContentType = MimeTypeProvider.GetMimeType(file.Name);
            response.ContentLength64 = file.Length;
            await file.CopyToAsync(response.OutputStream);
        }
    }

    private static string? FindFile(string urlPath, out bool needsSlash)
    {
        needsSlash = false;
        ServerSettings settings = ConfigurationManager.Instance.Settings;
        string urlPrefix = "/" + settings.Path.Trim('/') + "/";
        if (!urlPath.StartsWith(urlPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        string currentPath = Path.GetFullPath(settings.StaticPath, AppContext.BaseDirectory);
        if (!IsAccessiblePath(currentPath))
            return null;
        
        string relativePath = urlPath[urlPrefix.Length..];
        foreach (string segment in relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            string name = Uri.UnescapeDataString(segment);
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith('.') || name.EndsWith(' '))
                return null;

            currentPath = Path.Combine(currentPath, name);
            if (!IsAccessiblePath(currentPath))
                return null;
        }

        bool endsWithSlash = urlPath.EndsWith('/');
        if (File.Exists(currentPath))
        {
            if (endsWithSlash)
                return null;

            return currentPath;
        }

        string indexPath = Path.Combine(currentPath, "index.html");
        if (!File.Exists(indexPath) || !IsAccessiblePath(indexPath))
            return null;

        needsSlash = !endsWithSlash;
        return indexPath;
    }

    private static bool IsAccessiblePath(string path)
    {
        if (!Path.Exists(path))
            return false;

        return !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
    }
}
