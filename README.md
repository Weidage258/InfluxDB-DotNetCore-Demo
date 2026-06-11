# InfluxDB .NET Core 入门示例

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8-blue.svg)](https://dotnet.microsoft.com/)
[![InfluxDB](https://img.shields.io/badge/InfluxDB-2.x-purple.svg)](https://www.influxdata.com/)

> 一个面向初学者的 InfluxDB + .NET Core 入门示例项目。通过工业设备传感器数据场景，演示时序数据库的写入、查询（LINQ）、删除等核心操作。

---

## 项目能学到什么？

- InfluxDB 核心概念：Measurement、Tag、Field、Timestamp
- Docker 安装和配置 InfluxDB 2.x
- .NET 8 通过 `InfluxDB.Client` 连接 InfluxDB
- 使用 `InfluxDB.Client.Linq` 进行类型安全的 LINQ 查询
- 依赖注入（DI）管理 InfluxDB 客户端生命周期

## 快速开始

### 1. 启动 InfluxDB（Docker）

```cmd
docker run -d --name influxdb -p 8086:8086 -v influxdb-data:/var/lib/influxdb2 -v influxdb-config:/etc/influxdb2 -e DOCKER_INFLUXDB_INIT_MODE=setup -e DOCKER_INFLUXDB_INIT_USERNAME=admin -e DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678 -e DOCKER_INFLUXDB_INIT_ORG=my-org -e DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket -e DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token influxdb:2.7
```

### 2. 运行项目

```cmd
cd src\InfluxDBDemo.Console
dotnet run
```

### 3. 查看效果

程序会自动写入 100 条模拟传感器数据，然后执行两个 LINQ 查询并输出结果。

## 项目结构

```
InfluxDB_Demo/
├── docs/
│   ├── InfluxDB-Beginner-Tutorial.md         # 小白入门教程（推荐先看）
│   └── InfluxDB-Installation-Guide.md        # 安装配置指南
├── src/
│   └── InfluxDBDemo.Console/
│       ├── Program.cs                         # 主程序入口
│       ├── Models/
│       │   └── SensorData.cs                  # 数据模型（POCO）
│       ├── Services/
│       │   ├── InfluxDbService.cs             # 核心服务（写入+查询）
│       │   └── DataSimulator.cs               # 模拟数据生成器
│       ├── Configuration/
│       │   └── InfluxDbSettings.cs            # 配置模型
│       └── appsettings.json                   # 连接配置
└── README.md
```

## 核心代码示例

### 数据模型

```csharp
[Measurement("sensor_data")]
public class SensorData
{
    [Column("device_id", IsTag = true)]
    public string DeviceId { get; set; }

    [Column("temperature")]
    public double Temperature { get; set; }

    [Column("pressure")]
    public double Pressure { get; set; }

    [Column("vibration")]
    public double Vibration { get; set; }

    [Column(IsTimestamp = true)]
    public DateTime Timestamp { get; set; }
}
```

### LINQ 查询

```csharp
// 按设备 + 时间范围查询
var query = from s in InfluxDBQueryable<SensorData>.Queryable(bucket, org, queryApi)
            where s.DeviceId == "CNC-Machine-001"
            where s.Timestamp > DateTime.UtcNow.AddHours(-1)
            select s;

// 异常数据 Top N
var query = (from s in InfluxDBQueryable<SensorData>.Queryable(bucket, org, queryApi)
             where s.Temperature > 80.0
             orderby s.Temperature descending
             select s).Take(5);
```

## 文档

- [小白入门教程](docs/InfluxDB-Beginner-Tutorial.md) — 从零开始，手把手教你安装到增删改查
- [安装配置指南](docs/InfluxDB-Installation-Guide.md) — Docker/Windows/Linux 多种安装方式

## 技术栈

| 组件 | 版本 |
|------|------|
| .NET | 8.0+ |
| InfluxDB.Client | 5.x |
| InfluxDB.Client.Linq | 4.x |
| InfluxDB | 2.7 |

## 参考资料

- [InfluxDB 官方文档](https://docs.influxdata.com/influxdb/v2.7/)
- [InfluxDB C# Client](https://github.com/influxdata/influxdb-client-csharp)
- [InfluxDB LINQ Provider](https://github.com/influxdata/influxdb-client-csharp/tree/master/Client.Linq)

## 许可证

[MIT License](LICENSE)
