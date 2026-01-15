// 子类注册信息（对应 LCSubclassInfo）
using System;

/// <summary>
/// MySQLObject子类的注册信息类
/// 存储表名、子类构造函数和API端点映射关系
/// </summary>
public class MySQLSubclassInfo
{
    /// <summary>
    /// 数据表名称
    /// </summary>
    public string TableName { get; }

    /// <summary>
    /// 子类构造函数（用于创建实例）
    /// </summary>
    public Func<MySQLObject> Constructor { get; }

    /// <summary>
    /// 可选：API端点地址
    /// </summary>
    public string Endpoint { get; }

    /// <summary>
    /// 构造函数，初始化子类注册信息
    /// </summary>
    /// <param name="tableName">数据表名称</param>
    /// <param name="constructor">子类构造函数</param>
    /// <param name="endpoint">API端点地址</param>
    public MySQLSubclassInfo(string tableName, Func<MySQLObject> constructor, string endpoint)
    {
        TableName = tableName;
        Constructor = constructor;
        Endpoint = endpoint;
    }
}