namespace MiniHttpServer.Framework.Configuration;

public class ServerSettings
{
    public SmtpSettings Smtp { get; set; } = new();

    public string Host { get; set; } = System.Net.IPAddress.Loopback.ToString();

    public int Port { get; set; }
 
    public string StaticPath { get; set; } = "static";

    public string Path { get; set; } = string.Empty;
}