# InfluxDB 小白入门教程

> 本教程面向零基础开发者，手把手教你从安装到用 .NET 操作 InfluxDB 时序数据库。

---

## 目录

1. [InfluxDB 是什么？](#1-influxdb-是什么)
2. [核心概念（必读）](#2-核心概念必读)
3. [Docker 安装 InfluxDB](#3-docker-安装-influxdb)
4. [Web UI 初始化配置](#4-web-ui-初始化配置)
5. [.NET 项目搭建](#5-net-项目搭建)
6. [数据写入（Create）](#6-数据写入create)
7. [数据查询（Read）](#7-数据查询read)
8. [数据删除（Delete）](#8-数据删除delete)
9. [完整运行效果](#9-完整运行效果)
10. [常见问题排查](#10-常见问题排查)

---

## 1. InfluxDB 是什么？

InfluxDB 是一个专门用来存**时间序列数据**的数据库。

**什么是时间序列数据？** 就是带时间戳的数据，每隔一段时间记录一条：

```
2024-01-01 10:00:00  温度=25.3°C  设备=CNC-001
2024-01-01 10:00:01  温度=25.5°C  设备=CNC-001
2024-01-01 10:00:02  温度=26.1°C  设备=CNC-001
```

**典型应用场景：**
- 工厂设备传感器监控（温度、压力、振动）
- 服务器性能监控（CPU、内存、网络）
- 物联网（IoT）设备数据采集
- 股票行情数据

**和 MySQL 的对比：**

| 对比项 | MySQL | InfluxDB |
|--------|-------|----------|
| 适合场景 | 用户、订单等业务数据 | 传感器、监控等时序数据 |
| 数据模型 | 表、行、列 | Measurement、Tag、Field、Timestamp |
| 查询语言 | SQL | Flux / LINQ |
| 写入性能 | 一般 | 极高（每秒百万级） |
| 数据过期 | 手动删除 | 自动过期策略（Retention Policy） |

---

## 2. 核心概念（必读）

InfluxDB 的数据模型和 MySQL 完全不同，先搞懂这几个概念：

### 2.1 四大核心概念

```
一条数据长这样：
┌─────────────────────────────────────────────────────────────────┐
│  sensor_data, device_id=CNC-001  temperature=25.3,pressure=5.2  │  1704067200000
│  ─────────────  ────────────────  ───────────────────────────────  ─────────────
│  Measurement     Tag              Field                           Timestamp
└─────────────────────────────────────────────────────────────────┘
```

| 概念 | 类比 MySQL | 说明 | 示例 |
|------|-----------|------|------|
| **Bucket** | 数据库 | 数据存储的地方 | `sensor_bucket` |
| **Measurement** | 表名 | 数据的分类 | `sensor_data` |
| **Tag** | 索引列 | 被索引，查询快，适合设备ID等有限值 | `device_id=CNC-001` |
| **Field** | 数据列 | 存储实际测量值，不被索引 | `temperature=25.3` |
| **Timestamp** | 时间列 | 每条数据必须有，自动索引 | `2024-01-01 10:00:00` |

### 2.2 Tag 和 Field 的区别（重要）

```
Tag：device_id=CNC-001   → 值是字符串，会被索引，查询快
                              适合：设备ID、机房名称、区域（有限的几个值）

Field：temperature=25.3   → 值是数字/布尔/字符串，不被索引
                              适合：温度、压力、CPU使用率（无限多的值）
```

**一句话记住：用来过滤的放 Tag，用来计算的放 Field。**

### 2.3 和关系数据库的映射

本项目中的 C# 类就体现了这个映射关系：

```csharp
[Measurement("sensor_data")]          // ← 类似 MySQL 的表名
public class SensorData
{
    [Column("device_id", IsTag = true)]   // ← Tag：设备标识（会被索引）
    public string DeviceId { get; set; }

    [Column("temperature")]               // ← Field：温度值（不索引）
    public double Temperature { get; set; }

    [Column("pressure")]                  // ← Field：压力值
    public double Pressure { get; set; }

    [Column("vibration")]                 // ← Field：振动频率
    public double Vibration { get; set; }

    [Column(IsTimestamp = true)]          // ← Timestamp：时间戳
    public DateTime Timestamp { get; set; }
}
```

---

## 3. Docker 安装 InfluxDB

### 3.1 前置要求

- 已安装 [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Docker 正在运行（任务栏有 Docker 图标）

### 3.2 一条命令启动

打开 **CMD**（不要用 PowerShell），执行：

```cmd
docker run -d --name influxdb -p 8086:8086 -v influxdb-data:/var/lib/influxdb2 -v influxdb-config:/etc/influxdb2 -e DOCKER_INFLUXDB_INIT_MODE=setup -e DOCKER_INFLUXDB_INIT_USERNAME=admin -e DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678 -e DOCKER_INFLUXDB_INIT_ORG=my-org -e DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket -e DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token influxdb:2.7
```

### 3.3 参数逐个解释

| 参数 | 值 | 含义 |
|------|------|------|
| `-d` | - | 后台运行 |
| `--name` | `influxdb` | 容器名称 |
| `-p 8086:8086` | - | 映射端口，8086 是 InfluxDB 的 Web UI 和 API 端口 |
| `-v influxdb-data` | `/var/lib/influxdb2` | 持久化数据目录（重启不丢数据） |
| `DOCKER_INFLUXDB_INIT_MODE` | `setup` | 首次启动时自动初始化 |
| `DOCKER_INFLUXDB_INIT_USERNAME` | `admin` | 管理员用户名 |
| `DOCKER_INFLUXDB_INIT_PASSWORD` | `admin12345678` | 管理员密码（至少8位） |
| `DOCKER_INFLUXDB_INIT_ORG` | `my-org` | 组织名称（多租户隔离用） |
| `DOCKER_INFLUXDB_INIT_BUCKET` | `sensor_bucket` | 默认存储桶名称 |
| `DOCKER_INFLUXDB_INIT_ADMIN_TOKEN` | `my-super-secret-token` | API 访问令牌 |

### 3.4 验证是否成功

```cmd
docker ps
```

看到 `influxdb` 容器状态是 `Up` 就说明成功了。

### 3.5 关于持久化卷的坑

> **重要提示**：`DOCKER_INFLUXDB_INIT_*` 参数只在**首次初始化**时生效。
> 如果你删除容器重新 `docker run`，但没删卷（`influxdb-data`），旧数据还在，
> 新的配置不会覆盖旧数据。

彻底重建的正确姿势：

```cmd
docker rm -f influxdb
docker volume rm influxdb-data influxdb-config
docker run -d --name influxdb ...（完整命令）
```

---

## 4. Web UI 初始化配置

### 4.1 打开浏览器

访问：http://localhost:8086

### 4.2 登录

使用刚才设置的账号密码：

```
用户名：admin
密码：admin12345678
```

### 4.3 界面介绍

登录后你会看到几个主要功能：

```
┌─────────────────────────────────────────────────┐
│  InfluxDB UI                                    │
├─────────────────────────────────────────────────┤
│                                                 │
│  [Data Explorer]    ← 查看和查询数据            │
│  [Dashboards]       ← 创建监控仪表盘            │
│  [Tasks]            ← 定时任务                  │
│  [Alerts]           ← 告警规则                  │
│  [Settings]         ← Buckets、Tokens 等配置    │
│                                                 │
└─────────────────────────────────────────────────┘
```

### 4.4 查看 Bucket

点击左侧 **Settings** → **Buckets**，你会看到：

- `sensor_bucket` — 我们创建的存储桶
- `_monitoring` — 系统监控用
- `_tasks` — 系统任务用

---

## 5. .NET 项目搭建

### 5.1 创建项目

```cmd
dotnet new sln -n InfluxDBDemo
dotnet new console -n InfluxDBDemo.Console -o src\InfluxDBDemo.Console
dotnet sln add src\InfluxDBDemo.Console\InfluxDBDemo.Console.csproj
cd src\InfluxDBDemo.Console
```

### 5.2 安装 NuGet 包

```cmd
dotnet add package InfluxDB.Client
dotnet add package InfluxDB.Client.Linq
dotnet add package Microsoft.Extensions.Configuration.Json
dotnet add package Microsoft.Extensions.DependencyInjection
dotnet add package Microsoft.Extensions.Logging.Console
```

### 5.3 配置文件 `appsettings.json`

```json
{
  "InfluxDb": {
    "Url": "http://localhost:8086",
    "Token": "my-super-secret-token",
    "Org": "my-org",
    "Bucket": "sensor_bucket"
  }
}
```

**注意：Bucket 名称不要用连字符 `-`，用下划线 `_`，否则 LINQ 查询会报错。**

### 5.4 项目结构

```
InfluxDBDemo.Console/
├── appsettings.json              ← 配置文件（连接信息）
├── Program.cs                    ← 主程序入口
├── Models/
│   └── SensorData.cs             ← 数据模型（POCO 实体）
├── Services/
│   ├── InfluxDbService.cs        ← 核心服务（增删改查）
│   └── DataSimulator.cs          ← 模拟数据生成器
└── Configuration/
    └── InfluxDbSettings.cs       ← 配置模型类
```

---

## 6. 数据写入（Create）

### 6.1 定义数据模型

```csharp
using InfluxDB.Client.Core;

[Measurement("sensor_data")]
public class SensorData
{
    [Column("device_id", IsTag = true)]     // Tag：设备ID
    public string DeviceId { get; set; }

    [Column("temperature")]                  // Field：温度
    public double Temperature { get; set; }

    [Column("pressure")]                     // Field：压力
    public double Pressure { get; set; }

    [Column("vibration")]                    // Field：振动
    public double Vibration { get; set; }

    [Column(IsTimestamp = true)]             // Timestamp：时间
    public DateTime Timestamp { get; set; }
}
```

### 6.2 初始化客户端

```csharp
// 创建客户端（整个应用只创建一个，用完 Dispose）
var client = new InfluxDBClient("http://localhost:8086", "my-super-secret-token");
```

### 6.3 写入单条数据

```csharp
using var writeApi = client.GetWriteApi();

var data = new SensorData
{
    DeviceId = "CNC-Machine-001",
    Temperature = 25.3,
    Pressure = 5.2,
    Vibration = 12.5,
    Timestamp = DateTime.UtcNow
};

// 参数：数据、时间精度、Bucket、Org
writeApi.WriteMeasurement(data, WritePrecision.Ms, "sensor_bucket", "my-org");
writeApi.Flush();
```

### 6.4 批量写入

```csharp
using var writeApi = client.GetWriteApi();

var dataList = new List<SensorData>
{
    new SensorData { DeviceId = "CNC-001", Temperature = 25.3, Timestamp = DateTime.UtcNow },
    new SensorData { DeviceId = "CNC-002", Temperature = 30.1, Timestamp = DateTime.UtcNow },
    new SensorData { DeviceId = "Robot-001", Temperature = 28.5, Timestamp = DateTime.UtcNow }
};

foreach (var data in dataList)
{
    writeApi.WriteMeasurement(data, WritePrecision.Ms, "sensor_bucket", "my-org");
}

writeApi.Flush();  // 确保数据全部发送
```

### 6.5 写入时发生了什么？

你的 C# 对象会被自动转换成 InfluxDB 行协议格式：

```
C# 对象：
  SensorData { DeviceId="CNC-001", Temperature=25.3, Pressure=5.2 }

转换后的行协议：
  sensor_data,device_id=CNC-001 temperature=25.3,pressure=5.2 1704067200000
  ──────────── ────────────────  ────────────────────────────  ─────────────
  Measurement  Tag               Field                         Timestamp(ms)
```

---

## 7. 数据查询（Read）

InfluxDB 支持两种查询方式：
- **LINQ**（推荐 .NET 开发者使用）：类型安全，编译时检查
- **Flux**（原生查询语言）：功能更强大，但语法较复杂

### 7.1 创建 LINQ 查询对象

```csharp
var queryApi = client.GetQueryApiSync();

// 官方推荐的 LINQ 写法
var queryable = InfluxDBQueryable<SensorData>.Queryable(
    "sensor_bucket",   // Bucket 名称
    "my-org",          // 组织名称
    queryApi);
```

### 7.2 查询 1：按设备 + 时间范围过滤

```csharp
var deviceId = "CNC-Machine-001";

var query = from s in queryable
            where s.DeviceId == deviceId                    // Tag 过滤
            where s.Timestamp > DateTime.UtcNow.AddHours(-1) // 最近1小时
            select s;

var results = query.ToList();
```

**生成的 Flux 查询（等价）：**

```flux
from(bucket: "sensor_bucket")
  |> range(start: -1h)
  |> filter(fn: (r) => r["_measurement"] == "sensor_data")
  |> filter(fn: (r) => r["device_id"] == "CNC-Machine-001")
```

### 7.3 查询 2：条件过滤 + 排序 + 取 Top N

```csharp
// 温度超过 80°C 的 Top 5 异常数据
var query = (from s in queryable
             where s.Temperature > 80.0         // Field 过滤
             orderby s.Temperature descending   // 降序排列
             select s).Take(5);                 // 取前5条

var results = query.ToList();
```

### 7.4 查询 3：多条件组合

```csharp
var query = from s in queryable
            where s.DeviceId == "CNC-Machine-001"  // 设备过滤
            where s.Temperature > 30.0             // 温度阈值
            where s.Timestamp > DateTime.UtcNow.AddHours(-24)  // 24小时内
            orderby s.Timestamp descending         // 按时间倒序
            select s;
```

### 7.5 LINQ 操作符对照表

| LINQ 操作 | 作用 | Flux 等价 |
|-----------|------|-----------|
| `where x == "A"` | 等值过滤 | `filter(fn: (r) => r["x"] == "A")` |
| `where x > 10` | 范围过滤 | `filter(fn: (r) => r["x"] > 10)` |
| `where x > time` | 时间范围 | `range(start: -Nh)` |
| `orderby x` | 升序 | `sort(columns: ["x"])` |
| `orderby x descending` | 降序 | `sort(columns: ["x"], desc: true)` |
| `.Take(N)` | 取前N条 | `limit(n: N)` |
| `.Skip(N)` | 跳过N条 | `limit(offset: N)` |

---

## 8. 数据删除（Delete）

### 8.1 通过代码删除

InfluxDB 没有传统意义上的 UPDATE 和 DELETE SQL 语句，但可以通过 API 删除数据：

```csharp
// 删除指定时间范围的数据
var deleteApi = client.GetDeleteApi();

await deleteApi.Delete(
    DateTime.UtcNow.AddDays(-7),  // 开始时间
    DateTime.UtcNow,              // 结束时间
    "device_id=CNC-Machine-001",  // Tag 过滤条件
    "sensor_bucket",              // Bucket
    "my-org"                      // Org
);
```

### 8.2 通过 Web UI 删除

1. 打开 http://localhost:8086
2. 点击 **Settings** → **Buckets**
3. 找到 `sensor_bucket`，点击右侧的垃圾桶图标
4. 选择时间范围，确认删除

### 8.3 通过 CLI 删除

```cmd
docker exec influxdb influx delete --bucket sensor_bucket --org my-org --token my-super-secret-token --start 1970-01-01T00:00:00Z --stop 2026-12-31T23:59:59Z --predicate "device_id=CNC-Machine-001"
```

### 8.4 注意事项

> InfluxDB 的删除操作是**逻辑删除**，数据不会立即从磁盘移除，而是被标记为已删除。
> 对于时序数据库来说，更常见的做法是设置**数据保留策略（Retention Policy）**，
> 让过期数据自动清理。

设置 Bucket 保留 30 天数据：

```cmd
docker exec influxdb influx bucket update --name sensor_bucket --retention 720h --token my-super-secret-token --org my-org
```

---

## 9. 完整运行效果

运行 `dotnet run` 后的输出：

```
=== InfluxDB .NET 8 最佳实践演示 ===

--- 演示 1: 写入传感器数据 ---
生成 100 条模拟传感器数据
设备列表: CNC-Machine-001, CNC-Machine-002, Robot-Arm-001, Conveyor-Belt-001, Furnace-001
info: 成功写入 100 条传感器数据
数据写入完成！

--- 演示 2: 查询特定设备数据 ---
查询设备 [CNC-Machine-001] 最近 1 小时的数据...
查询到 15 条数据:
┌──────────────────┬──────────┬──────────┬──────────┬─────────────────────┐
│ 设备ID           │ 温度(°C) │ 压力(bar)│ 振动(Hz) │ 时间戳              │
├──────────────────┼──────────┼──────────┼──────────┼─────────────────────┤
│ CNC-Machine-001  │    45.23 │     5.67 │    12.45 │ 2024-01-01 10:30:00 │
│ CNC-Machine-001  │    88.50 │     7.89 │    45.20 │ 2024-01-01 10:29:00 │
│ ... 共 15 条数据 ...
└──────────────────┴──────────┴──────────┴──────────┴─────────────────────┘

--- 演示 3: 查询异常数据（温度 > 80°C） ---
查询温度超过 80°C 的 Top 5 条数据...
查询到 5 条异常数据:
┌──────────────────┬──────────┬──────────┬──────────┬─────────────────────┐
│ 设备ID           │ 温度(°C) │ 压力(bar)│ 振动(Hz) │ 时间戳              │
├──────────────────┼──────────┼──────────┼──────────┼─────────────────────┤
│ Furnace-001      │    99.87 │     9.12 │    62.30 │ 2024-01-01 10:25:00 │
│ CNC-Machine-002  │    95.40 │     8.45 │    55.10 │ 2024-01-01 10:28:00 │
│ Robot-Arm-001    │    92.15 │     6.78 │    48.90 │ 2024-01-01 10:22:00 │
│ CNC-Machine-001  │    88.50 │     7.89 │    45.20 │ 2024-01-01 10:29:00 │
│ Conveyor-Belt-001│    83.20 │     5.34 │    41.50 │ 2024-01-01 10:27:00 │
└──────────────────┴──────────┴──────────┴──────────┴─────────────────────┘

info: InfluxDB 客户端已释放
=== 演示完成 ===
```

---

## 10. 常见问题排查

### Q1: `could not find bucket "xxx"`

**原因**：配置文件里的 Bucket 名称和 InfluxDB 里实际的不一致。

**排查方法**：

```cmd
docker exec influxdb influx bucket list --token my-super-secret-token --org my-org
```

检查输出的 Name 列，确保和 `appsettings.json` 里的完全一致。

### Q2: `Connection refused` 或 `No connection could be made`

**原因**：InfluxDB 没启动或者端口不对。

**排查方法**：

```cmd
docker ps
```

确认容器正在运行。如果没有，重新启动：

```cmd
docker start influxdb
```

### Q3: `unauthorized access`

**原因**：Token 不正确。

**排查方法**：在 Web UI 中检查 Token：Settings → API Tokens。

### Q4: 查询返回空结果

**排查步骤**：
1. 先确认数据写入成功（看日志有没有 `成功写入`）
2. 检查查询的时间范围是否正确
3. 在 Web UI 的 Data Explorer 中手动查询验证

### Q5: Bucket 名称用连字符报错

**原因**：InfluxDB LINQ Provider 对含连字符 `-` 的 Bucket 名称支持不好。

**解决方案**：Bucket 名称统一用下划线 `_`，例如 `sensor_bucket` 而不是 `sensor-bucket`。

---

## 附录：快速命令速查

```cmd
:: 启动 InfluxDB
docker run -d --name influxdb -p 8086:8086 -v influxdb-data:/var/lib/influxdb2 -v influxdb-config:/etc/influxdb2 -e DOCKER_INFLUXDB_INIT_MODE=setup -e DOCKER_INFLUXDB_INIT_USERNAME=admin -e DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678 -e DOCKER_INFLUXDB_INIT_ORG=my-org -e DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket -e DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token influxdb:2.7

:: 彻底重建（删卷重建）
docker rm -f influxdb && docker volume rm influxdb-data influxdb-config && docker run -d --name influxdb ...（同上）

:: 查看 Bucket
docker exec influxdb influx bucket list --token my-super-secret-token --org my-org

:: 手动创建 Bucket
docker exec influxdb influx bucket create --name my_bucket --org my-org --token my-super-secret-token

:: 健康检查
curl http://localhost:8086/health

:: 运行项目
cd src\InfluxDBDemo.Console && dotnet run
```
