namespace MiniHttpServer.Framework.Configuration;

public class SmtpSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string Sender { get; set; } = "";
    public string AppPassword { get; set; } = "";
}
