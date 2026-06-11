using InfluxDBDemo.Console.Configuration;
using InfluxDBDemo.Console.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InfluxDBDemo.Console;

/// <summary>
/// InfluxDB 演示程序主入口
/// 展示工业设备传感器数据的写入与查询最佳实践
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        System.Console.WriteLine("=== InfluxDB .NET 8 最佳实践演示 ===\n");

        // 1. 构建配置
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        // 2. 配置依赖注入容器
        var services = new ServiceCollection();

        // 注册配置
        services.Configure<InfluxDbSettings>(
            configuration.GetSection(InfluxDbSettings.SectionName));

        // 注册日志
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // 注册 InfluxDB 服务（单例模式，确保资源安全释放）
        services.AddSingleton<InfluxDbService>();

        var serviceProvider = services.BuildServiceProvider();

        // 3. 获取服务实例
        var influxDbService = serviceProvider.GetRequiredService<InfluxDbService>();
        var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            // 演示 1：生成并写入模拟数据
            await DemoWriteDataAsync(influxDbService, logger);

            // 演示 2：查询特定设备数据
            await DemoQueryByDeviceAsync(influxDbService, logger);

            // 演示 3：查询异常数据
            await DemoQueryAnomaliesAsync(influxDbService, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "程序执行过程中发生错误");
            System.Console.WriteLine($"\n错误: {ex.Message}");
        }
        finally
        {
            // 释放资源
            influxDbService.Dispose();
            serviceProvider.Dispose();
        }

        System.Console.WriteLine("\n=== 演示完成 ===");
    }

    /// <summary>
    /// 演示数据写入
    /// </summary>
    static async Task DemoWriteDataAsync(
        InfluxDbService service,
        ILogger logger)
    {
        System.Console.WriteLine("\n--- 演示 1: 写入传感器数据 ---");

        // 生成 100 条模拟数据
        var sensorData = DataSimulator.GenerateSensorData(100);
        var dataList = sensorData.ToList();

        System.Console.WriteLine($"生成 {dataList.Count} 条模拟传感器数据");
        System.Console.WriteLine("设备列表: " +
            string.Join(", ", DataSimulator.GetDeviceIds()));

        // 批量写入数据
        await service.WriteSensorDataAsync(dataList);

        System.Console.WriteLine("数据写入完成！");
    }

    /// <summary>
    /// 演示按设备 ID 查询
    /// </summary>
    static async Task DemoQueryByDeviceAsync(
        InfluxDbService service,
        ILogger logger)
    {
        System.Console.WriteLine("\n--- 演示 2: 查询特定设备数据 ---");

        var deviceId = "CNC-Machine-001";
        var hours = 1;

        System.Console.WriteLine($"查询设备 [{deviceId}] 最近 {hours} 小时的数据...");

        var results = await service.QueryByDeviceIdAsync(deviceId, hours);

        if (results.Count > 0)
        {
            System.Console.WriteLine($"查询到 {results.Count} 条数据:");
            System.Console.WriteLine("┌──────────────────┬──────────┬──────────┬──────────┬─────────────────────┐");
            System.Console.WriteLine("│ 设备ID           │ 温度(°C) │ 压力(bar)│ 振动(Hz) │ 时间戳              │");
            System.Console.WriteLine("├──────────────────┼──────────┼──────────┼──────────┼─────────────────────┤");

            foreach (var data in results.Take(5)) // 只显示前 5 条
            {
                System.Console.WriteLine(
                    $"│ {data.DeviceId,-16} │ {data.Temperature,8:F2} │ {data.Pressure,8:F2} │ {data.Vibration,8:F2} │ {data.Timestamp:yyyy-MM-dd HH:mm:ss} │");
            }

            if (results.Count > 5)
                System.Console.WriteLine($"│ ... 共 {results.Count} 条数据 ...                              │");

            System.Console.WriteLine("└──────────────────┴──────────┴──────────┴──────────┴─────────────────────┘");
        }
        else
        {
            System.Console.WriteLine("未查询到数据（请确保已写入数据且 InfluxDB 正在运行）");
        }
    }

    /// <summary>
    /// 演示查询异常数据
    /// </summary>
    static async Task DemoQueryAnomaliesAsync(
        InfluxDbService service,
        ILogger logger)
    {
        System.Console.WriteLine("\n--- 演示 3: 查询异常数据（温度 > 80°C） ---");

        var threshold = 80.0;
        var topN = 5;

        System.Console.WriteLine($"查询温度超过 {threshold}°C 的 Top {topN} 条数据...");

        var results = await service.QueryTopAnomaliesAsync(threshold, topN);

        if (results.Count > 0)
        {
            System.Console.WriteLine($"查询到 {results.Count} 条异常数据:");
            System.Console.WriteLine("┌──────────────────┬──────────┬──────────┬──────────┬─────────────────────┐");
            System.Console.WriteLine("│ 设备ID           │ 温度(°C) │ 压力(bar)│ 振动(Hz) │ 时间戳              │");
            System.Console.WriteLine("├──────────────────┼──────────┼──────────┼──────────┼─────────────────────┤");

            foreach (var data in results)
            {
                System.Console.WriteLine(
                    $"│ {data.DeviceId,-16} │ {data.Temperature,8:F2} │ {data.Pressure,8:F2} │ {data.Vibration,8:F2} │ {data.Timestamp:yyyy-MM-dd HH:mm:ss} │");
            }

            System.Console.WriteLine("└──────────────────┴──────────┴──────────┴──────────┴─────────────────────┘");
        }
        else
        {
            System.Console.WriteLine("未查询到异常数据");
        }
    }
}
