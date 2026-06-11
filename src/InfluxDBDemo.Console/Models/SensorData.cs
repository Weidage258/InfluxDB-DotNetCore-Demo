using InfluxDB.Client.Core;

namespace InfluxDBDemo.Console.Models;

/// <summary>
/// 传感器遥测数据实体类
/// 映射 InfluxDB 中的 Measurement（类似关系数据库的表）
/// </summary>
[Measurement("sensor_data")]
public class SensorData
{
    /// <summary>
    /// 设备标识符 - Tag（标签）
    /// Tag 会被索引，适合用于过滤查询，值应为有限集合
    /// </summary>
    [Column("device_id", IsTag = true)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// 温度值（摄氏度）- Field（字段）
    /// Field 存储实际测量值，不会被索引
    /// </summary>
    [Column("temperature")]
    public double Temperature { get; set; }

    /// <summary>
    /// 压力值（bar）- Field
    /// </summary>
    [Column("pressure")]
    public double Pressure { get; set; }

    /// <summary>
    /// 振动频率（Hz）- Field
    /// </summary>
    [Column("vibration")]
    public double Vibration { get; set; }

    /// <summary>
    /// 数据采集时间戳 - Timestamp
    /// InfluxDB 自动使用此字段作为时间索引
    /// </summary>
    [Column(IsTimestamp = true)]
    public DateTime Timestamp { get; set; }
}
