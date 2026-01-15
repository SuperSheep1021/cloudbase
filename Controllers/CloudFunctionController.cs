using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace helloworld_csharp.Controllers
{
    // 云函数控制器，路由前缀：/api/functions/[方法名]
    [ApiController]
    [Route("api/functions/[action]")]
    public class CloudFunctionController : ControllerBase
    {
        // 云函数 1：查询用户信息（POST 触发，符合 CloudBase 习惯）
        [HttpPost]
        public IActionResult GetUserInfo([FromBody] Dictionary<string, object> request)
        {
            try
            {
                // 1. 获取前端传入的参数（对应 CloudBase 原生云函数的 event 参数）
                if (!request.ContainsKey("userId"))
                {
                    return BadRequest(new
                    {
                        code = -1,
                        message = "缺少参数：userId",
                        data = default(object)
                    });
                }
                string userId = request["userId"].ToString();

                // 2. 自定义业务逻辑（示例：模拟查询数据库）
                var userInfo = new
                {
                    userId = userId,
                    userName = "测试用户_" + userId,
                    age = new Random().Next(18, 30),
                    createTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                // 3. 返回标准化结果（方便前端处理）
                return Ok(new
                {
                    code = 0,
                    message = "查询成功",
                    data = userInfo
                });
            }
            catch (Exception ex)
            {
                // 异常处理：返回错误信息
                return BadRequest(new
                {
                    code = -2,
                    message = "查询失败：" + ex.Message,
                    data = default(object)
                });
            }
        }

        // 云函数 2：新增数据（可根据需求扩展）
        [HttpPost]
        public IActionResult AddData([FromBody] Dictionary<string, object> request)
        {
            try
            {
                // 获取传入的内容参数
                if (!request.ContainsKey("content"))
                {
                    return BadRequest(new { code = -1, message = "缺少参数：content", data = default(object) });
                }
                string content = request["content"].ToString();

                // 模拟新增数据逻辑（生成唯一 ID）
                var result = new
                {
                    id = Guid.NewGuid().ToString(),
                    content = content,
                    status = "已新增",
                    createTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return Ok(new { code = 0, message = "新增成功", data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { code = -2, message = "新增失败：" + ex.Message, data = default(object) });
            }
        }


        [HttpPost]
        public IActionResult TestFunc([FromBody] Dictionary<string, object> request)
        {
            var userInfo = new
            {
                result = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            Console.WriteLine("TestFunc成功");
            return Ok(new { code = 0, message = "新增成功", data = userInfo });
        }

        [HttpPost]
        public async Task<IActionResult> QueryUsers([FromBody] Dictionary<string, object> request)
        {
            MySqlQuery<Users> query = new MySqlQuery<Users>("users");
            var list = await query.Find();
            return Ok(new { code = 0, message = "查询成功", data = list });
        }
        [HttpPost]
        public async Task<IActionResult> QueryUsersCount([FromBody] Dictionary<string, object> request)
        {
            MySqlQuery<Users> query = new MySqlQuery<Users>("users");
            var count = await query.Count();
            return Ok(new { code = 0, message = "查询成功", data = count });
        }

        [HttpPost]
        public async Task<IActionResult> QueryBeforeTodayUsers([FromBody] Dictionary<string, object> request)
        {
            MySqlQuery<Users> query = new MySqlQuery<Users>("users");
            query.WhereLessThan("createdAt", DateTime.Now.AddHours(-1) );
            var result =await query.Find();
            return Ok(new { code = 0, message = "查询成功", data = result });
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] Dictionary<string, object> request)
        {
            foreach (var kv in request) 
            {
                Console.WriteLine($"{kv.Key} = {kv.Value}");
            }

            var userObj = new Users();
            userObj.Increment("id",1);
            userObj.Name = request["name"] as string;
            userObj.Pop = "pop";
            await userObj.Save();
            return Ok(new { code = 0, message = "创建", data = userObj });
        }

        [HttpPost]
        public async Task<IActionResult> GetNameEqual([FromBody] Dictionary<string, object> request)
        {
            MySqlQuery<Users> query = new MySqlQuery<Users>("users");
            query.WhereEqualTo("name", request["name"]);
            var result = await query.First();
            return Ok(new { code = 0, message = "查询成功", data = result });
        }

        [HttpPost]
        public async Task<IActionResult> CreateTables([FromBody] Dictionary<string, object> request)
        {
            MySQLObject obj = new MySQLObject("TestTable");
            obj["name"] = "aa";
            return Ok(new { code = 0, message = "查询成功", data = await obj.Save() });
        }
    }
}
