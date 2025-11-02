using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using Addons.Logging;
using Microsoft.AspNetCore.Hosting;

namespace Addons.Server.Provider
{
    //Connection Type Class
    //Used for defining connections in the server setup.
    public enum ConnectionType
    {
        HTTP = 0,
        HTTPS
    }

    //Certificate Data Class
    //Defines the data required to load a form with 'listenOptions.UseHttps'
    public class CertifcateData
    {
        public string c_Path;
        public string c_Password;
        public CertifcateData()
        {
            c_Path = "";
            c_Password = "";
        }
        public CertifcateData(string path, string password)
        {
            c_Path = path;
            c_Password = password;
        }
    }

    //Web Server Instance Class
    public class IWebServer
    {
        private bool _useInternalLogger = false;
        private WebApplication? _App;
        private protected WebApplicationBuilder _Builder;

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

            _Builder = builder;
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
                await next();
            });

            app.Lifetime.ApplicationStarted.Register(() => app.Logger.LogInformation("Started the Server"));
            app.Lifetime.ApplicationStopping.Register(() => app.Logger.LogWarning("Stopping Server...."));
            app.Lifetime.ApplicationStopped.Register(() => app.Logger.LogCritical("Server Has Stopped")); //Optional

            if (Directory.Exists($"{Environment.CurrentDirectory}/site"))
            {
                app.Logger.LogInformation("Site Directory already exists.");
                app.Logger.LogInformation("All HTML and derivative files should go inside this folder.");

            }
            else
            {
                app.Logger.LogError("Site Directory does not exists,.");
                app.Logger.LogWarning("Creating \"./site\" Directory");
                Directory.CreateDirectory($"{Environment.CurrentDirectory}/site");
                app.Logger.LogWarning("Done!");
            }

            _App = app;
        }

        /// <summary>
        /// Adds an Endpoint to the Application.
        /// </summary>
        /// <param name="endpoint"> A string of the route, don't include addresses here. </param>
        /// <param name="function"> A Function to be called once this Endpoint is reached, useful for loading pages separetly. </param>
        public void AddEndpoint(string endpoint, Delegate function)
        {
            _App!.MapGet(endpoint, function);
        }


        /// <summary>
        /// Adds a connection type to the Application Settings.
        /// </summary>
        /// <param name="connectionType"> HTTPS or HTTP </param>
        /// <param name="port"> Which port on your system you want to bind your address to. </param>
        /// <param name="cert"> Certificate Loader Data, such as filename and password. </param>
        public void AddConnection(ConnectionType connectionType, int port, CertifcateData? cert = null)
        {
            _Builder.WebHost.ConfigureKestrel(options =>
            {
                switch (connectionType)
                {
                    //Setups HTTP port
                    case ConnectionType.HTTP:
                        options.ListenAnyIP(port);
                        break;
                    //Setups an HTTPS Connection
                    //Might use the Default dev certficate from DOT Net
                    //Use 'dotnet dev-certs https --check' to see your active certificates
                    //You can alsoprovide an HTTPS certificate
                    //Like a PFX file for instance, construct a CertificateData and pass it to the function
                    case ConnectionType.HTTPS:
                        options.ListenAnyIP(port, listenOptions =>
                        {
                            if (cert == null)
                            {
                                listenOptions.UseHttps();
                            }
                            else
                            {
                                listenOptions.UseHttps(cert.c_Path, cert.c_Password);
                            }
                        });
                        break;
                    default:
                        break;
                }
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
