using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

namespace helloworld_csharp
{
    /// <summary>
    /// .NET Core 3.1 核心配置类，负责服务注册和中间件管道配置
    /// 适配 CloudBase Run 部署要求，支持 C# 云函数运行
    /// </summary>
    //public class Startup
    //{
    //    // .NET Core 3.1 构造函数注入配置（可选）
    //    public IConfiguration Configuration { get; }
    //    public Startup(IConfiguration configuration)
    //    {
    //        Configuration = configuration;
    //    }

    //    public void ConfigureServices(IServiceCollection services)
    //    {
    //        // 3.1 启用控制器（必须添加，否则 API 无法访问）
    //        services.AddControllers()
    //                // 3.1 修复 Newtonsoft.Json 兼容问题
    //                .AddNewtonsoftJson();

    //        // 3.1 健康检查（CloudBase Run 必备）
    //        services.AddHealthChecks();
    //    }

    //    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    //    {
    //        if (env.IsDevelopment())
    //        {
    //            app.UseDeveloperExceptionPage(); // 3.1 开发环境异常页
    //        }

    //        // 3.1 中间件顺序（不可乱）
    //        app.UseHttpsRedirection();
    //        app.UseRouting();
    //        app.UseAuthorization();

    //        app.UseEndpoints(endpoints =>
    //        {

    //            // 健康检查接口（3.1 完全兼容）
    //            endpoints.MapHealthChecks("/health", new HealthCheckOptions
    //            {
    //                ResponseWriter = async (context, report) =>
    //                {
    //                    context.Response.ContentType = "application/json";
    //                    await context.Response.WriteAsync("{\"status\":\"healthy\"}");
    //                }
    //            });

    //            // 基础接口
    //            endpoints.MapGet("/", async context =>
    //            {
    //                await context.Response.WriteAsync("Hello CloudBase Run (.NET Core 3.1)!");
    //            });

    //            // CloudBase 数据库演示接口
    //            //endpoints.MapGet("/cb-db", async context =>
    //            //{
    //            //    var db = context.RequestServices.GetRequiredService<Database>();
    //            //    try
    //            //    {
    //            //        // 1.2.0 版本 GetAsync 调用（适配 SDK 1.2.0）
    //            //        var queryResult = await db.Collection("users").GetAsync();
    //            //        var firstData = queryResult.Data?.FirstOrDefault();

    //            //        // 序列化返回（.NET Core 3.1 写法）
    //            //        var response = new { code = 0, data = firstData };
    //            //        string json = JsonConvert.SerializeObject(response);
    //            //        context.Response.ContentType = "application/json; charset=utf-8";
    //            //        await context.Response.WriteAsync(json);
    //            //    }
    //            //    catch (System.Exception ex)
    //            //    {
    //            //        var errorResponse = new { code = -1, message = ex.Message };
    //            //        string errorJson = JsonConvert.SerializeObject(errorResponse);
    //            //        context.Response.ContentType = "application/json; charset=utf-8";
    //            //        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    //            //        await context.Response.WriteAsync(errorJson);
    //            //    }
    //            //});

    //            // 控制器路由（3.1 核心）
    //            endpoints.MapControllers();
    //        });
    //    }
    //}


    public class Startup
    {
        // This method gets called by the runtime. Use this method to add services to the container.
        // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers().AddNewtonsoftJson();
            services.AddHealthChecks();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            Console.WriteLine($"env.IsDevelopment:{env.IsDevelopment() }");

            // 3.1 中间件顺序（不可乱）
            app.UseHttpsRedirection();
            app.UseRouting();
            //app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet("/", async context =>
                {
                    await context.Response.WriteAsync("Hello World!\n");
                });

                endpoints.MapControllers();
            });
        }
    }
}