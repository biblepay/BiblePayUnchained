
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Wisej.Core;

namespace BBP.WIDGET.UI
{
    /// <summary>
    /// The Startup class configures services and the app's request pipeline.
    /// For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940.
    /// </summary>
    public class Startup
    {
        public static string SessionID = string.Empty;
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }
        public IConfiguration Configuration { get; }

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                WebRootPath = "./"
            });

            var app = builder.Build();
            app.UseWisej();
            app.UseFileServer();
            app.UseDeveloperExceptionPage();
            app.Run();
        }
    }
}
