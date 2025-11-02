# MINI-SERVER
A minimal C# Web-Server for small services.

# Features
- Minimal Styled Functions, run a sample server within 5 lines of code.
- Fully documented and ready to use.
- Certificates can be used by passing two strings to a class.
    - Or not passing anything and just using [Dev Certificates](#HTTPS).
- Example included.
- Fancy Logging.

# Minimal Example

``` C#
var server = new IWebServer(true); //Creates a server instance with the internal logger
server.AddConnection(ConnectionType.HTTP, 5000); //Binds an HTTP connection to port 5000
server.Build(); //Builds the server configuration
server.AddEndpoint("/", () => Results.Text("Hello World - The C# Web Server is running fine!")); //Adds an example Endpoint
server.Run(); //Run the server

//Optional
//Hangs the console before closing so you can read the logs
//Press enter to close
//Console.ReadLine(); 
```
The previous example:
- Creates a WebServer Instance
    - Also enables the internal logging
- Bind an HTTP connection to Port 5000
- Builds the server settings.
- Add an example endpoint.
- Run the server.

Access it using `localhost:5000` and see the magic happens.

# HTTPS
If you want to run HTTPS but doesn't have a valid certificate, use the `dotnet` command:
```powershell
dotnet dev-certs https --check
```
If it shows some certificate, check if it is Trusted and Valid using:
```powershell
dotnet dev-certs https --check --trust
```
_____________________________________
Now, if no certificate shows up, use:
```powershell
dotnet dev-certs https --trust
```
This creates a simple dev certificate, and better, you don't even have to load it, just add:
``` C#
server.AddConnection(ConnectionType.HTTPS, 5001);
```
This will launch your server on HTTPS as well.
_____________________________________
If you have a valid certificate is just as simple:
``` C#
server.AddConnection(ConnectionType.HTTPS, 5001, new ("CertificateFile.pfx", "super_secret_password"));
```
Done, this will load a certificate into a new CertificateData class and be passed to the Function.

# Contributing
If you find any bug or exploitable code, please open an issue, i'd be happy to look into that.

Thanks for using Mini-Server.
