using InfluxDBDemo.Console.Models;

namespace InfluxDBDemo.Console.Services;

/// <summary>
/// 传感器数据模拟器
/// 用于生成测试数据，模拟工业设备的遥测数据
/// </summary>
public class DataSimulator
{
    private static readonly Random _random = new();

    // 预定义的设备 ID 列表
    private static readonly string[] _deviceIds =
    [
        "CNC-Machine-001",
        "CNC-Machine-002",
        "Robot-Arm-001",
        "Conveyor-Belt-001",
        "Furnace-001"
    ];

    /// <summary>
    /// 生成指定数量的模拟传感器数据
    /// </summary>
    /// <param name="count">生成数据条数</param>
    /// <returns>传感器数据集合</returns>
    public static IEnumerable<SensorData> GenerateSensorData(int count = 100)
    {
        var dataList = new List<SensorData>();
        var baseTime = DateTime.UtcNow;

        for (int i = 0; i < count; i++)
        {
            var deviceId = _deviceIds[_random.Next(_deviceIds.Length)];

            // 生成随机的传感器读数
            // 温度：20-100°C（偶尔生成异常高温）
            // 压力：1-10 bar
            // 振动：0-50 Hz（偶尔生成异常高振动）
            var temperature = _random.NextDouble() * 80 + 20; // 20-100°C
            var pressure = _random.NextDouble() * 9 + 1;      // 1-10 bar
            var vibration = _random.NextDouble() * 50;        // 0-50 Hz

            // 随机生成异常数据（10%概率）
            if (_random.Next(10) == 0)
            {
                temperature = _random.NextDouble() * 20 + 85; // 85-105°C（高温异常）
                vibration = _random.NextDouble() * 30 + 40;   // 40-70 Hz（高振动异常）
            }

            // 时间戳：从过去 N 小时到现在的均匀分布
            var timestamp = baseTime.AddMinutes(-_random.Next(0, 60));

            dataList.Add(new SensorData
            {
                DeviceId = deviceId,
                Temperature = Math.Round(temperature, 2),
                Pressure = Math.Round(pressure, 2),
                Vibration = Math.Round(vibration, 2),
                Timestamp = timestamp
            });
        }

        return dataList;
    }

    /// <summary>
    /// 获取所有设备 ID 列表
    /// </summary>
    public static string[] GetDeviceIds() => _deviceIds;
}
