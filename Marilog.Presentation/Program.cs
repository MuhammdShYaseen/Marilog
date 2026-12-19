namespace Marilog.Presentation
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // The same data folders as Server and Personal (C:\Marilog); appsettings.json keeps the rest.
            builder.Configuration.AddInMemoryCollection(MarilogDataSettings.Paths());

            MarilogApiHost.Build(builder).Run();
        }
    }
}