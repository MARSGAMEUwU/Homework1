namespace MiniHttpServer.Framework.Configuration;

public class ServerSettings
{
    public int Port { get; set; }
 
    public string StaticPath { get; set; } = "static";

    public string Path { get; set; } = string.Empty;
}