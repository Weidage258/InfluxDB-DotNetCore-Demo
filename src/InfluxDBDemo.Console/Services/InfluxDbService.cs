using InfluxDB.Client;
using InfluxDB.Client.Api.Domain;
using InfluxDB.Client.Linq;
using InfluxDBDemo.Console.Configuration;
using InfluxDBDemo.Console.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfluxDBDemo.Console.Services;

/// <summary>
/// InfluxDB 核心服务
/// 封装数据写入和 LINQ 查询操作，实现 IDisposable 确保资源安全释放
/// </summary>
public class InfluxDbService : IDisposable
{
    private readonly InfluxDBClient _client;
    private readonly InfluxDbSettings _settings;
    private readonly ILogger<InfluxDbService> _logger;
    private readonly QueryApiSync _queryApi;
    private bool _disposed;

    public InfluxDbService(
        IOptions<InfluxDbSettings> settings,
        ILogger<InfluxDbService> logger)
    {
        _settings = settings.Value;
        _logger = logger;

        // 初始化 InfluxDB 客户端（单例模式，整个应用生命周期复用）
        _client = new InfluxDBClient(_settings.Url, _settings.Token);
        _queryApi = _client.GetQueryApiSync();

        _logger.LogInformation("InfluxDB 客户端已初始化: {Url}", _settings.Url);
    }

    /// <summary>
    /// 创建 LINQ 可查询对象
    /// 使用 InfluxDBQueryable&lt;T&gt;.Queryable() 是官方推荐的 LINQ 用法
    /// </summary>
    private IQueryable<SensorData> CreateQueryable()
    {
        return InfluxDBQueryable<SensorData>.Queryable(
            _settings.Bucket,
            _settings.Org,
            _queryApi);
    }

    /// <summary>
    /// 批量写入传感器数据
    /// </summary>
    public async Task WriteSensorDataAsync(IEnumerable<SensorData> dataList)
    {
        try
        {
            using var writeApi = _client.GetWriteApi();

            foreach (var data in dataList)
            {
                writeApi.WriteMeasurement(data, WritePrecision.Ms, _settings.Bucket, _settings.Org);
            }

            writeApi.Flush();
            _logger.LogInformation("成功写入 {Count} 条传感器数据", dataList.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "写入传感器数据失败");
            throw;
        }

        await Task.CompletedTask;
    }

    /// <summary>
    /// 查询 1：获取特定设备在最近 N 小时内的所有数据（LINQ 写法）
    /// </summary>
    public async Task<List<SensorData>> QueryByDeviceIdAsync(string deviceId, int hours = 1)
    {
        try
        {
            // LINQ 标准查询语法
            var query = from s in CreateQueryable()
                        where s.DeviceId == deviceId
                        where s.Timestamp > DateTime.UtcNow.AddHours(-hours)
                        select s;

            var results = query.ToList();

            _logger.LogInformation(
                "查询到设备 {DeviceId} 最近 {Hours} 小时的数据 {Count} 条",
                deviceId, hours, results.Count);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询设备数据失败: {DeviceId}", deviceId);
            throw;
        }
    }

    /// <summary>
    /// 查询 2：获取温度超过阈值的 Top N 异常数据（LINQ 写法）
    /// </summary>
    public async Task<List<SensorData>> QueryTopAnomaliesAsync(double threshold = 80.0, int topN = 5)
    {
        try
        {
            // LINQ 标准查询语法 + 排序 + 分页
            var query = (from s in CreateQueryable()
                         where s.Temperature > threshold
                         orderby s.Temperature descending
                         select s).Take(topN);

            var results = query.ToList();

            _logger.LogInformation(
                "查询到温度超过 {Threshold}°C 的异常数据 Top {TopN} 条",
                threshold, topN);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询异常数据失败");
            throw;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _client?.Dispose();
                _logger.LogInformation("InfluxDB 客户端已释放");
            }
            _disposed = true;
        }
    }
}
