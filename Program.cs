using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;


namespace helloworld_csharp
{
    //public class Program
    //{
    //    public static async Task Main(string[] args)
    //    {
    //        Console.WriteLine($"start Main");
    //        System.Console.OutputEncoding = System.Text.Encoding.UTF8;
    //        System.Console.InputEncoding = System.Text.Encoding.UTF8;

    //        var config = new ConfigurationBuilder()
    //        .AddJsonFile("appsettings.json")
    //        .Build();
    //        Console.WriteLine($"config");

    //        string envId = Environment.GetEnvironmentVariable("envId");
    //        Console.WriteLine($"envId:{envId}");
    //        HelpService.App = CloudBaseApp.Init(envId, 30000);

    //        var connectionString = config.GetConnectionString("DefaultConnection");
    //        Console.WriteLine(connectionString);

    //        try
    //        {
    //            using var connection = new MySqlConnection(connectionString);
    //            await connection.OpenAsync();
    //            Console.WriteLine($"connection success");

    //            using var command = new MySqlCommand("SELECT VERSION()", connection);
    //            var version = command.ExecuteScalar();
    //            Console.WriteLine($"Connected to: {version}");
    //        }
    //        catch (Exception ex)
    //        {
    //            Console.WriteLine($"Connection failed: {ex.Message}");
    //        }


    //        CreateHostBuilder(args).Build().Run();

            
    //        //AuthState state =await HelpService.App.Auth.GetAuthStateAsync();

    //        //if (state == null)
    //        //{
    //        //    state = await HelpService.App.Auth.SignInAnonymouslyAsync();
    //        //    Console.WriteLine($"AuthState:{state.AccessToken}");
    //        //}

    //        //services.AddSingleton(HelpService.App);
    //        //// 1.2.0 版本：cbApp.Database 是 TencentCloudBase.Database 类型，注册正确
    //        //services.AddSingleton(HelpService.App.Auth);
    //        //services.AddSingleton(HelpService.App.Db);
    //        //services.AddSingleton(HelpService.App.Storage);
    //        //services.AddSingleton(HelpService.App.Function);



            
    //    }

    //    // .NET Core 3.1 标准的 IHostBuilder 写法
    //    public static IHostBuilder CreateHostBuilder(string[] args)
    //    {
    //        // 1. CloudBase Run 端口适配（3.1 完全兼容）
    //        string port = Environment.GetEnvironmentVariable("PORT") ?? "80";
    //        string url = $"http://0.0.0.0:{port}"; // 3.1 支持字符串插值

    //        return Host.CreateDefaultBuilder(args)
    //            // 扩展：配置文件（3.1 推荐写法）
    //            .ConfigureAppConfiguration((hostingContext, config) =>
    //            {
    //                config.SetBasePath(hostingContext.HostingEnvironment.ContentRootPath)
    //                      .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    //                      .AddJsonFile($"appsettings.{hostingContext.HostingEnvironment.EnvironmentName}.json", optional: true)
    //                      .AddEnvironmentVariables(); // 优先读取 CloudBase Run 环境变量
    //            })
    //            .ConfigureWebHostDefaults(webBuilder =>
    //            {
    //                webBuilder.UseStartup<Startup>()
    //                          .UseUrls(url)
    //                          // 2. 日志配置（适配 .NET Core 3.1）
    //                          .ConfigureLogging((context, logging) =>
    //                          {
    //                              logging.ClearProviders();
    //                              // 3.1 控制台日志配置（简化版，兼容 CloudBase Run）
    //                              logging.AddConsole(options =>
    //                              {
    //                                  options.Format = Microsoft.Extensions.Logging.Console.ConsoleLoggerFormat.Systemd;
    //                                  options.TimestampFormat = "[yyyy-MM-dd HH:mm:ss] ";
    //                              });
    //                              logging.AddDebug();
    //                              // 3.1 日志级别配置
    //                              //logging.SetMinimumLevel(context.HostingEnvironment.IsProduction()
    //                              //    ? LogLevel.Warning
    //                              //    : LogLevel.Information);
    //                              logging.SetMinimumLevel(LogLevel.Trace);
    //                          });
    //            })
    //            // 3. 注册 CloudBase 单例（适配 3.1 DI）
    //            .ConfigureServices( (context, services) =>
    //            {
                    
    //                //var auth = HelpService.App.Auth;
    //                //AuthState authState = await auth.SignInAnonymouslyAsync();

    //                //CloudFunctionController test = new CloudFunctionController();
    //                //await test.TestFunc2Async(new System.Collections.Generic.Dictionary<string, object>() {
    //                //    { "a",1}
    //                //});

    //                //try
    //                //{
    //                //    AuthState authState = await auth.SignInAnonymouslyAsync();
    //                //    if (authState == null || string.IsNullOrEmpty(authState.AccessToken))
    //                //    {
    //                //        Console.WriteLine("ANONYMOUS_LOGIN_FAILED：匿名登录失败，未获取到 access_token");
    //                //    }
    //                //    else
    //                //    {
    //                //        Console.WriteLine($"匿名登录成功！AccessToken：{authState.AccessToken.Substring(0, 20)}...");
    //                //    }
    //                //}
    //                ////// 方式B：若 SDK 不支持，直接构造 HTTP 请求（兜底方案）
    //                ////// 捕获 CloudBase 专属异常（优先）
    //                ////catch (CloudBaseException ex)
    //                ////{
    //                ////    Console.WriteLine($"CloudBase 异常：Code={ex.Code}，Message={ex.Message}");
    //                ////}
    //                //// 捕获所有其他异常
    //                //catch (Exception ex)
    //                //{
    //                //    Console.WriteLine($"系统异常：{ex.Message}");
    //                //    Console.WriteLine($"异常堆栈：{ex.StackTrace}");
    //                //}

    //                //var token = context.Request.Headers["X-CLOUDBASE-TOKEN"].FirstOrDefault();
    //                //cbApp.Auth.au(token); // 设置用户 token
    //                // 后续查询数据库会自动携带用户身份，匹配权限规则
    //                //var authState = await cbApp.Auth.SignInAnonymouslyAsync();
    //            });
    //    }
    //}

    public class Program
    {
        public static IConfigurationRoot Configuration;
        public static void Main(string[] args)
        {
            System.Console.OutputEncoding = System.Text.Encoding.UTF8;
            System.Console.InputEncoding = System.Text.Encoding.UTF8;
            Configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
            CreateHostBuilder(args).Build().Run();
        }
        public static IHostBuilder CreateHostBuilder(string[] args)
        {
            string port = "80";
            string url = String.Concat("http://0.0.0.0:", port);

            return Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>().UseUrls(url).ConfigureLogging((context, logging) =>
                    {
                        logging.ClearProviders();
                        // 3.1 控制台日志配置（简化版，兼容 CloudBase Run）
                        logging.AddConsole(options =>
                        {
                            options.Format = Microsoft.Extensions.Logging.Console.ConsoleLoggerFormat.Systemd;
                            options.TimestampFormat = "[yyyy-MM-dd HH:mm:ss] ";
                        });
                        logging.AddDebug();
                        // 3.1 日志级别配置
                        //logging.SetMinimumLevel(context.HostingEnvironment.IsProduction()
                        //    ? LogLevel.Warning
                        //    : LogLevel.Information);
                        logging.SetMinimumLevel(LogLevel.Trace);
                    });
                }).ConfigureServices( (context, services) => 
                {
                    //string envId = Configuration.GetSection("CloudBase").GetValue<string>("EnvId");
                    //CloudBaseApp.Init(envId, 30000);
                    SQLService.Initialtion(Configuration);
                });
        }
    }
}