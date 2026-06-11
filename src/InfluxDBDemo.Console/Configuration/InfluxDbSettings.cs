namespace InfluxDBDemo.Console.Configuration;

/// <summary>
/// InfluxDB 连接配置模型
/// 对应 appsettings.json 中的 InfluxDb 节点
/// </summary>
public class InfluxDbSettings
{
    /// <summary>
    /// 配置节名称
    /// </summary>
    public const string SectionName = "InfluxDb";

    /// <summary>
    /// InfluxDB 服务器地址
    /// 例如：http://localhost:8086
    /// </summary>
    public string Url { get; set; } = "http://localhost:8086";

    /// <summary>
    /// API 认证令牌
    /// 在 InfluxDB UI 中生成的 Token
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// 组织名称
    /// InfluxDB 中的 Organization 概念，用于多租户隔离
    /// </summary>
    public string Org { get; set; } = string.Empty;

    /// <summary>
    /// 存储桶名称
    /// 类似于数据库的概念，数据存储在 Bucket 中
    /// </summary>
    public string Bucket { get; set; } = string.Empty;
}
