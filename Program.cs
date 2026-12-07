using Microsoft.AspNetCore.Http;
using MiniServer.Server;

namespace WebServer
{
    internal class Program
    {
        static IWebServer server = new IWebServer(true); //Creates a new server instance with internal log enabled
        static void Main(string[] args)
        {
            //Connection Definition
            server.AddConnection(5000);
            server.AddRateLimit();

            //Builds current configs
            server.Build();

            Console.WriteLine($"Application Web Root Path - {server.GetWebRootPath()}");

            //Endpoint definitions:

            //Root Endpoint
            server.AddEndpoint(EndpointType.GET,"/", () => Results.Text("Hello World - The C# Web Server is running fine!"));
            //HTML Endpoint
            server.AddEndpoint(EndpointType.GET, "/index", DeliverIndex);
            server.AddEndpoint(EndpointType.GET, "/index.json", DeliverIndexJSON);

            //Runs the server
            server.Run();

            //Hangs the console so the user can read the logs before closing.
            Console.ReadLine();
        }

        static async Task<IResult> DeliverIndexJSON()
        {
            return Results.Json( new {message = "success"});
        }

        static async Task DeliverIndex(HttpContext context)
        {
            var file = $"{server.GetWebRootPath()}/index.html";
            if (File.Exists(file))
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(file);
                
                /*
                //In case of issue, try this
                //https://stackoverflow.com/questions/51368919/unable-to-write-to-httpcontexts-response-body-in-asp-net-core-2-1s-middleware
                var iter = 0;
                checkpoint:
                try
                {

                    if (!context.Response.HasStarted)
                    {
                        context.Response.ContentType = "text/html; charset=utf-8";
                        await context.Response.SendFileAsync(file);
                    }

                }
                catch (Exception e)
                {
                    if (iter != 4)
                    {
                        server.GetApplication().Logger.LogError($"An error has occurred\nError: {e}\n\nTrying Again\n");
                        iter++;
                        goto checkpoint;
                    }
                    else
                    {
                        if (!context.Response.HasStarted)
                        {
                            //IFeatureCollection has been disposed.
                            server.GetApplication().Logger.LogError($"Critical Error has occurred:\nError: {e}\n\nClosing Connection");
                            context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        }

                        //var stream = new MemoryStream();
                        //var writer = new StreamWriter(stream);
                        //writer.Write("400 - Bad Request");

                        //context.Response.Body = stream;
                    }
                }
                */
            }
            else
            {
                //If a page is not found, try to find a custom fallback 404 page
                //if even that fails, retunrn plain text.
                var fallback = $"{Environment.CurrentDirectory}/wwwroot/404.html";
                if (File.Exists(fallback))
                {
                    context.Response.StatusCode = 404;
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(fallback);
                }
                else
                {
                    context.Response.StatusCode = 404;
                    await context.Response.WriteAsync("Page not Found :c");
                }
            }
        }


        //Deleted function
        /* static async void HandlePage(HttpContext context)
        {
            var file = $"{Environment.CurrentDirectory}/wwwroot/index.html";
            if (File.Exists(file))
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(file);
            }
            else
            {
                //If a page is not found, try to find a custom fallback 404 page
                //if even that fails, retunrn plain text.
                var fallback = $"{Environment.CurrentDirectory}/wwwroot/404.html";
                if (File.Exists(fallback))
                {
                    context.Response.StatusCode = 404;
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(fallback);
                }
                else
                {
                    context.Response.StatusCode = 404;
                    await context.Response.WriteAsync("Page not Found :c");
                }
            }
        } */
    }
}
