namespace Marilog.Presentation
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            MarilogApiHost.Build(builder).Run();
        }
    }
}