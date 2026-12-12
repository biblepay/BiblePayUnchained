using BBP.CORE.API.Database;
using BBP.CORE.API.Service;
using BBP.CORE.API.Utilities;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Security.Claims;
using static BMSCommon.Common;

namespace BiblePay.BMS
{




    public class StartupConfig
    {
        public static double LOCAL_VERSION = 3.03;
        public static string WebRootPath = String.Empty;
        public void ConfigureServices(IServiceCollection services)
        {
            /*
            services.AddCors(o => o.AddPolicy("CorsPolicy", builder =>
            {
                builder.WithOrigins(new string[] {
                    "https://social.biblepay.org",
                    "https://localhost:8443", "https://*", "http://localhost", "https://localhost" })
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            }));
            */
            WebRootPath = Path.GetFullPath("wwwroot");
            //
            //_env.WebRootPath here.

			services.AddControllers();
			services.AddResponseCaching();
			// Quant: one shared live TastyTrade (DXLink) connection; idle until a quote is requested.
			services.AddSingleton<BBP.CORE.API.Brokerage.TastyTrade.MarketDataHub>();
			services.AddHostedService(sp => sp.GetRequiredService<BBP.CORE.API.Brokerage.TastyTrade.MarketDataHub>());
			// Quant: SignalR push of quotes to WIDGET.UI servers (hub at /hubs/quant, pushed every 250 ms).
			services.AddSignalR();
			services.AddHostedService<BBP.CORE.API.Brokerage.Streaming.QuantStreamPusher>();
			// Quant: steps auto-work orders toward a fill (bms.conf quant_autowork = 0 turns it off on this server).
			services.AddHostedService<BBP.CORE.API.Brokerage.TastyTrade.QuantAutoWorker>();
			BBP.CORE.API.Utilities.DriveRateLimit.Add(services);   // per-IP limit on the public Drive routes
			services.AddMvcCore().AddApiExplorer();

			services.AddSwaggerGen(options =>
			{

				options.SwaggerDoc("v1", new OpenApiInfo
				{
					Version = LOCAL_VERSION.ToString(),
					Title = "BBP.CORE.API",
					Description = "Back End CryptoCurrency Services",

				});
			});

            // Get bms config
            string sMyConfValueForTemple = BMSCommon.Common.GetConfigKeyValue("abc");
		}


        public static IHostBuilder CreateHostBuilder(string[] args, string sBindURL, IEnumerable<ServiceDescriptor> services) =>
            Host.CreateDefaultBuilder(args).ConfigureAppConfiguration((hostingContext, config) =>
			{
				//IWebHostEnvironment? env = (IWebHostEnvironment?)hostingContext.HostingEnvironment;

				config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
				.AddJsonFile($"appsettings.{hostingContext.HostingEnvironment.EnvironmentName}.json", 
                    optional: true, reloadOnChange: true); // obbponal extra provider

				config.AddEnvironmentVariables(); // overwrites previous values
                
				if (args != null)
				{
					config.AddCommandLine(args);
				}
			})
				.ConfigureWebHostDefaults(webBuilder =>
                {
                    Log("*** USING BIND URL " + sBindURL);

                    if (!IsWindows())
                    {
                        webBuilder.UseKestrel(serverOptions =>
                        {
                            // Video sizes
                            serverOptions.Limits.MaxRequestHeadersTotalSize = 19500000;
                            serverOptions.Limits.MaxRequestBufferSize = 19500000;
                            serverOptions.Limits.RequestHeadersTimeout = new TimeSpan(35000);
                            serverOptions.Limits.MaxRequestBodySize = 70001001;
                        })
                       .ConfigureServices(collection =>
                       {
                           if (services == null)
                           {
                               return;
                           }
                       })
                       
                    .UseIISIntegration()
                    .UseUrls(sBindURL)
                    .UseStartup<BiblePay.BMS.StartupConfig>();
                    }
                    else
                    {
                        webBuilder.UseIIS().UseIISIntegration().UseUrls(sBindURL)
                        .UseStartup<BiblePay.BMS.StartupConfig>();
					}




                    // *****  BACKGROUND THREADS *****
                    System.Threading.Thread t = new Thread(QuantBilling.Looper);
                    
                    t.Start();

                    System.Threading.Thread tSyncer = new Thread(QuorumSyncer.Looper);
                    tSyncer.Start();

                    System.Threading.Thread tExchange = new Thread(ERCExchange.Looper);
                    tExchange.Start();

                    System.Threading.Thread tCoreSync = new Thread(CoreBlockSync.Syncer);
                    tCoreSync.Start(false);



                });
        public IConfigurationRoot Configuration { get; }

        [Obsolete]
        public StartupConfig(Microsoft.AspNetCore.Hosting.IHostingEnvironment env)
        {
            Global.msContentRootPath = env.ContentRootPath;

            IConfigurationBuilder builder = new ConfigurationBuilder()
                .SetBasePath(env.ContentRootPath)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true)
                .AddEnvironmentVariables();
            this.Configuration = builder.Build();
            string siteTitle = this.Configuration["ConnectionStrings:DefaultConnection"].ToStr();
        }
        
        public static int GetPort(string URL)
        {
            string[] pieces = URL.Split(':');
            if (pieces.Length > 1)
            {
                return (int)GetDouble(pieces[2]);
            }
            return 0;
        }
        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        #pragma warning disable
        public void Configure(IApplicationBuilder app, Microsoft.AspNetCore.Hosting.IHostingEnvironment env, ILoggerFactory loggerFactory)
        {
            if (env.IsDevelopment())
            {
				app.UseDeveloperExceptionPage();
			}
			else
            {
            }

            app.UseStaticFiles();

            // Swagger (a full map of every endpoint) is only served in Development, never in production.
            if (env.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint($"/swagger/v1/swagger.json", "Web API " + LOCAL_VERSION.ToString());
                });
            }

			app.UseRouting();
            // Before the response cache, so a cached file still counts toward the caller's per-IP limit.
            app.UseRateLimiter();
            //app.UseSession();
            app.UseResponseCaching();
            // app.UseManualIdentity() removed (2026-11-17): it labelled every request "Admin".
            // Callers are now authenticated by [RequireUser]/[RequireTemple] (Internal/APIAuthorizer.cs).


            app.UseAuthorization();

			app.UseEndpoints(endpoints =>
			{
				endpoints.MapControllers();
				endpoints.MapHub<BBP.CORE.API.Brokerage.Streaming.QuantStreamHub>(BBP.CORE.API.Brokerage.Streaming.QuantStreamHub.Path);
			});
        }
    }
}
