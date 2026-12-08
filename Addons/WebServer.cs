using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using MiniServer.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using System.Threading.RateLimiting;

namespace MiniServer.Server
{
    public enum EndpointType
    {
        GET = 0,
        POST,
        PUT,
        DELETE

    }

    //Web Server Instance Class
    public class IWebServer
    {
        private bool _useInternalLogger = false;
        private WebApplication? _App;
        private protected WebApplicationBuilder _Builder;
        private bool _useRateLimiter = false;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="internalLog"> Defines wether we will be using our custom Logger or the ASP Net Logger module. </param>
        public IWebServer(bool internalLog = false)
        {
            //Firstly defines whichever we should use the default or internal logger
            _useInternalLogger = internalLog;

            //Defines the builder class
            var builder = WebApplication.CreateBuilder();

            //Removes all default Logger providers from the builder
            builder.Logging.ClearProviders();

            //Checks if we are going to use ASP Net logging framework
            //Or the internal logging implementation (Addons/Logger.cs)
            if (!_useInternalLogger)
            {
                builder.Logging.AddConsole();
            }
            else
            {
                var InternalLogger = new Logger();
                builder.Logging.AddProvider(new InternalLoggerProvider(InternalLogger));
            }

            //Creates the default wwwroot directory and assigns it properly
            //As UseStaticFiles doesn't do any of that
            //Note that we do the assignment manually, using the SetCustomPath function is not viable
            //As _Builder has not been assigned a value yet and using builder.WebHost.UseWebRoot(path)
            //Crashes the app as it reports that it's not supported
            //(Note: also, i didn't like to use SetCustomPath right after assigning a value to the builder *pouts*)
            //So... Leave the SetCustomPath Functions to really set a new/custom path for the app's webroot
            if (!Directory.Exists($"{AppContext.BaseDirectory}/wwwroot"))
            {
                Console.WriteLine("WebRoot directory does not exists, creating one...");
                Directory.CreateDirectory($"{AppContext.BaseDirectory}/wwwroot");
                Console.WriteLine("Done!");
            }
            builder.Environment.WebRootPath = $"{AppContext.BaseDirectory}wwwroot";
            builder.Environment.WebRootFileProvider = new PhysicalFileProvider(builder.Environment.WebRootPath);

            _Builder = builder;
        }


        //Before building
        //Sets a custom path for your site
        //Docker: This sets the path INSIDE the container, not outside of it, Host Mounts are up to you,
        public void SetCustomPath(string path = "site")
        {
            //Defines a default path for the wwwroot path
            //https://learn.microsoft.com/en-us/aspnet/core/fundamentals/static-files?view=aspnetcore-9.0
            //GPT also helped
            _Builder.Environment.WebRootPath = $"{AppContext.BaseDirectory}{path}";
            _Builder.Environment.WebRootFileProvider = new PhysicalFileProvider(_Builder.Environment.WebRootPath);
        }

        //Before Building
        //Adds a Global Rate Limit per user
        public void AddRateLimit()
        {
            //Taken from:
            //https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-9.0
            _Builder.Services.AddRateLimiter(options =>
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
                factory: partition => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = 10,
                    QueueLimit = 0,
                    Window = TimeSpan.FromMinutes(1)
                }));
                _useRateLimiter = true;
            });
        }

        /// <summary>
        /// Builds the Application settings and sets up extra things (such as Directories).
        /// </summary>
        public void Build()
        {
            var app = _Builder.Build();

            //Defines the application Request pipeline middleware
            //This will call a log whenever a request is made
            //Showing the Method, Path and Remote Address of the request
            app.Use(async (context, next) =>
            {
                var logger = app.Logger;
                logger.LogWarning("Request Received:\n  Method: {method}\n  Path: {path}\n  Connection Address: {remote}", context.Request.Method, context.Request.Path, context.Connection.RemoteIpAddress);

                //Blocks direct HTML requests
                //Not so necessary but it keeps the URL schema clean
                //Only doing direct requests for resource files (.js/.css and such)
                //if (context.Request.Path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                //{
                //    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                //    await context.Response.WriteAsync("ACCESS - DENIED!");
                //    return;
                //}
                

                await next();
            });


            //app.UseDefaultFiles(); 

            //Blocks html requests
            //TODO: Check error when returning file
            app.UseStaticFiles();

            if (_useRateLimiter)
            {
                app.UseRateLimiter();
            }

            app.Lifetime.ApplicationStarted.Register(() => app.Logger.LogWarning("Started the Server"));
            app.Lifetime.ApplicationStopping.Register(() => app.Logger.LogWarning("Stopping Server...."));
            app.Lifetime.ApplicationStopped.Register(() => app.Logger.LogWarning("Server Has Stopped")); //Optional
            
            

            /*
            if (Directory.Exists($"{Environment.CurrentDirectory}/site"))
            {
                app.Logger.LogInformation("Site Directory already exists.");
                app.Logger.LogInformation($"All HTML and derivative files should go inside this folder. ({Environment.CurrentDirectory}/site)");

            }
            else
            {
                app.Logger.LogError("Site Directory does not exists,.");
                app.Logger.LogWarning("Creating \"./site\" Directory");
                Directory.CreateDirectory($"{Environment.CurrentDirectory}/site");
                app.Logger.LogWarning("Done!");
            }
            */

            _App = app;
        }

        /// <summary>
        /// Adds an Endpoint to the Application.
        /// </summary>
        /// <param name="endpoint_type"> An enum defining the CRUD operation type will be defined for the provided endpoint. </param>
        /// <param name="endpoint"> A string of the route, don't include addresses here. </param>
        /// <param name="function"> A Function to be called once this Endpoint is reached, useful for loading pages separetly. </param>
        public RouteHandlerBuilder? AddEndpoint(EndpointType endpoint_type, string endpoint, Delegate function)
        {
            switch (endpoint_type)
            {
                case EndpointType.GET:
                    return _App!.MapGet(endpoint, function);
                case EndpointType.POST:
                    return _App!.MapPost(endpoint, function);
                case EndpointType.PUT:
                    return _App!.MapPut(endpoint, function);
                case EndpointType.DELETE:
                    return _App!.MapDelete(endpoint, function);
                default:
                    return null;
            }
        }

        /*
        public void TestEndpoint()
        {
            _App.MapPost("/echo", async (HttpRequest req) =>
            {
                using var sr = new StreamReader(req.Body);
                var body = await sr.ReadToEndAsync();
                _App.Logger.LogInformation(body);
                return Results.Json(new { message = "Success!" });
            });
        }
        */


        /// <summary>
        /// Adds a connection to the Application Settings, for HTTPS we recommend a reverse proxy such as nginx
        /// </summary>
        /// <param name="port"> Which port on your system you want to bind your address to. </param>
        public void AddConnection(int port)
        {
            _Builder.WebHost.ConfigureKestrel(options =>
            {
                options.ListenAnyIP(port);
            });
        }
        /* public void Run(string ip, string port)
        {
            _App.Run($"http://{ip}:{port}");
        }
        public void Run(string? address)
        {
            _App.Run(address);
        } */
        /// <summary>
        /// Runs the Server using the defined settings (such as IP Address, Logger and such).
        /// </summary>
        public void Run()
        {
            _App!.Run();
        }

        /// <summary>
        /// Returns the Application itself.
        /// </summary>
        /// <returns> The WebApplication handle. </returns>
        public WebApplication GetApplication()
        {
            return _App!;
        }
        public string GetWebRootPath()
        {
            return _App!.Environment.WebRootPath;
        }
        /// <summary>
        /// Gets the Application Builder, don't use further than App.Build();
        /// </summary>
        /// <returns>Returns the WebApplicationBuilder instance. </returns>
        public WebApplicationBuilder GetBuilder()
        {
            return _Builder;
        }

    }
}
