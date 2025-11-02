using Microsoft.AspNetCore.Http;
using Addons.Server.Provider;

namespace WebServer
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var server = new IWebServer(true); //Creates a new server instance with internal log enabled

            //Connection Definitions
            server.AddConnection(ConnectionType.HTTP, 5000);
            server.AddConnection(ConnectionType.HTTPS, 5001);

            //Builds current configs
            server.Build();

            //Endpoint definitions:

            //Root Endpoint
            server.AddEndpoint("/", () => Results.Text("Hello World - The C# Web Server is running fine!"));
            //HTML Endpoint
            server.AddEndpoint("/index", DeliverIndex);

            //Runs the server
            server.Run();

            //Hangs the console so the user can read the logs before closing.
            Console.ReadLine();
        }

        static async void DeliverIndex(HttpContext context)
        {

            var file = $"{Environment.CurrentDirectory}/site/index.html";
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
