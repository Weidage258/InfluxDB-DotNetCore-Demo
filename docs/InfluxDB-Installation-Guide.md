# InfluxDB 2.x 安装与配置指南

## 目录

1. [概述](#概述)
2. [Docker 安装（推荐）](#docker-安装推荐)
3. [Windows 安装](#windows-安装)
4. [Linux 安装](#linux-安装)
5. [初始化配置](#初始化配置)
6. [基本验证](#基本验证)
7. [常见问题](#常见问题)

---

## 概述

InfluxDB 是一个开源的时序数据库，专门用于处理时间序列数据，如指标、分析、物联网传感器数据等。本指南介绍 InfluxDB 2.x 版本的安装和基本配置。

### 系统要求

- **内存**: 最少 2GB RAM（推荐 4GB+）
- **磁盘**: 最少 1GB 可用空间
- **CPU**: 2 核心以上
- **操作系统**: Linux、macOS、Windows

---

## Docker 安装（推荐）

Docker 是最简单、最推荐的安装方式，可以快速启动并避免环境依赖问题。

### 1. 拉取镜像

```bash
docker pull influxdb:2.7
```

### 2. 启动容器

```bash
docker run -d \
  --name influxdb \
  -p 8086:8086 \
  -v influxdb-data:/var/lib/influxdb2 \
  -v influxdb-config:/etc/influxdb2 \
  -e DOCKER_INFLUXDB_INIT_MODE=setup \
  -e DOCKER_INFLUXDB_INIT_USERNAME=admin \
  -e DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678 \
  -e DOCKER_INFLUXDB_INIT_ORG=my-org \
  -e DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket \
  -e DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token \
  influxdb:2.7
```
```
CMD
docker run -d --name influxdb -p 8086:8086 -v influxdb-data:/var/lib/influxdb2 -v influxdb-config:/etc/influxdb2 -e DOCKER_INFLUXDB_INIT_MODE=setup -e DOCKER_INFLUXDB_INIT_USERNAME=admin -e DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678 -e DOCKER_INFLUXDB_INIT_ORG=my-org -e DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket -e DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token influxdb:2.7
```
### 3. 参数说明

| 参数 | 说明 |
|------|------|
| `-p 8086:8086` | 映射 HTTP API 端口 |
| `-v influxdb-data` | 持久化数据目录 |
| `-v influxdb-config` | 持久化配置目录 |
| `DOCKER_INFLUXDB_INIT_MODE` | 初始化模式（setup 表示首次启动时初始化） |
| `DOCKER_INFLUXDB_INIT_USERNAME` | 管理员用户名 |
| `DOCKER_INFLUXDB_INIT_PASSWORD` | 管理员密码（至少 8 位） |
| `DOCKER_INFLUXDB_INIT_ORG` | 组织名称 |
| `DOCKER_INFLUXDB_INIT_BUCKET` | 默认 Bucket 名称 |
| `DOCKER_INFLUXDB_INIT_ADMIN_TOKEN` | API Token |

### 4. 验证容器运行

```bash
docker ps | grep influxdb
```

### 5. 查看日志

```bash
docker logs influxdb
```

### 6. 使用 Docker Compose（可选）

创建 `docker-compose.yml` 文件：

```yaml
version: '3.8'

services:
  influxdb:
    image: influxdb:2.7
    container_name: influxdb
    ports:
      - "8086:8086"
    volumes:
      - influxdb-data:/var/lib/influxdb2
      - influxdb-config:/etc/influxdb2
    environment:
      - DOCKER_INFLUXDB_INIT_MODE=setup
      - DOCKER_INFLUXDB_INIT_USERNAME=admin
      - DOCKER_INFLUXDB_INIT_PASSWORD=admin12345678
      - DOCKER_INFLUXDB_INIT_ORG=my-org
      - DOCKER_INFLUXDB_INIT_BUCKET=sensor_bucket
      - DOCKER_INFLUXDB_INIT_ADMIN_TOKEN=my-super-secret-token
    restart: unless-stopped

volumes:
  influxdb-data:
  influxdb-config:
```

启动命令：

```bash
docker-compose up -d
```

---

## Windows 安装

### 1. 下载安装包

访问官方下载页面：https://portal.influxdata.com/downloads/

选择 Windows 版本下载 `.zip` 文件。

### 2. 解压安装

```powershell
# 解压到指定目录
Expand-Archive -Path influxdb2-2.7.x-windows-amd64.zip -DestinationPath C:\InfluxDB

# 进入目录
cd C:\InfluxDB
```

### 3. 启动服务

```powershell
# 前台启动
.\influxd.exe

# 或注册为 Windows 服务（需要管理员权限）
sc.exe create InfluxDB binPath= "C:\InfluxDB\influxd.exe" start= auto
sc.exe start InfluxDB
```

### 4. 配置环境变量（可选）

将 `C:\InfluxDB` 添加到系统 PATH 环境变量中。

---

## Linux 安装

### Ubuntu/Debian

```bash
# 安装依赖
sudo apt-get update && sudo apt-get install -y gnupg2 curl wget

# 添加 InfluxDB GPG key
curl -sL https://repos.influxdata.com/influxdb.key | sudo apt-key add -

# 添加仓库
echo "deb https://repos.influxdata.com/ubuntu $(lsb_release -cs) stable" | sudo tee /etc/apt/sources.list.d/influxdb.list

# 安装
sudo apt-get update && sudo apt-get install -y influxdb2

# 启动服务
sudo systemctl start influxdb
sudo systemctl enable influxdb
```

### CentOS/RHEL

```bash
# 添加仓库
cat <<EOF | sudo tee /etc/yum.repos.d/influxdb.repo
[influxdb]
name = InfluxDB Repository
baseurl = https://repos.influxdata.com/centos/\$releasever/\$basearch/stable
enabled = 1
gpgcheck = 1
gpgkey = https://repos.influxdata.com/influxdb.key
EOF

# 安装
sudo yum install -y influxdb2

# 启动服务
sudo systemctl start influxdb
sudo systemctl enable influxdb
```

---

## 初始化配置

### 1. 访问 Web UI

启动 InfluxDB 后，访问：http://localhost:8086

### 2. 首次设置向导

如果使用 Docker 并设置了初始化环境变量，可以直接使用配置的用户名密码登录。

否则，需要通过 UI 完成初始设置：

1. 点击 "Get Started"
2. 填写以下信息：
   - **Username**: 管理员用户名
   - **Password**: 管理员密码
   - **Organization Name**: 组织名称（如 `my-org`）
   - **Bucket Name**: 默认 Bucket 名称（如 `sensor_bucket`）
3. 点击 "Continue"

### 3. 创建 API Token

1. 进入 UI 后，点击左侧菜单 "API Tokens"
2. 点击 "Generate API Token"
3. 选择权限：
   - **All Access Token**: 完全访问权限（推荐开发环境）
   - **Custom Token**: 自定义权限（推荐生产环境）
4. 复制生成的 Token

### 4. 配置说明

| 配置项 | 说明 | 示例值 |
|--------|------|--------|
| Organization | 组织/租户，用于隔离数据 | `my-org` |
| Bucket | 数据存储桶，类似数据库 | `sensor_bucket` |
| Retention Policy | 数据保留策略 | `30 days` / `infinite` |
| API Token | 访问凭证 | `my-super-secret-token` |

### 5. 通过 CLI 配置（可选）

```bash
# 配置连接信息
influx config create \
  --config-name default \
  --host-url http://localhost:8086 \
  --org my-org \
  --token my-super-secret-token \
  --active

# 创建 Bucket
influx bucket create \
  --name sensor_bucket \
  --org my-org \
  --retention 30d
```

---

## 基本验证

### 1. 使用 CLI 写入测试数据

```bash
# 写入一行数据
influx write \
  --bucket sensor_bucket \
  --org my-org \
  --precision s \
  "temperature,device_id=device-001 value=25.5 $(date +%s)"
```

### 2. 使用 Flux 查询数据

```bash
influx query \
  --bucket sensor_bucket \
  --org my-org \
  'from(bucket: "sensor_bucket") |> range(start: -1h) |> limit(n: 10)'
```

### 3. 使用 API 验证

```bash
# 健康检查
curl http://localhost:8086/health

# 查询数据
curl -H "Authorization: Token my-super-secret-token" \
  "http://localhost:8086/api/v2/query?org=my-org" \
  --data-urlencode 'query=from(bucket: "sensor_bucket") |> range(start: -1h) |> limit(n: 10)' \
  -H "Content-Type: application/vnd.flux"
```

### 4. 使用 InfluxDB UI 验证

1. 访问 http://localhost:8086
2. 点击左侧 "Data Explorer"
3. 选择 Bucket 和 Measurement
4. 查看查询结果

---

## 常见问题

### Q1: 端口被占用怎么办？

```bash
# 查看端口占用
netstat -tulpn | grep 8086

# 修改端口映射
docker run -p 9086:8086 ...
```

### Q2: 如何修改管理员密码？

```bash
# 通过 CLI
influx user password -n admin -p new-password
```

### Q3: 如何备份数据？

```bash
# 备份
influx backup /path/to/backup

# 恢复
influx restore /path/to/backup
```

### Q4: 如何查看日志？

```bash
# Docker 环境
docker logs influxdb

# Systemd 环境
sudo journalctl -u influxdb
```

### Q5: 生产环境建议

1. **禁用 UI 访问**: 通过防火墙限制 8086 端口
2. **使用 HTTPS**: 配置 TLS 证书
3. **定期备份**: 设置自动化备份任务
4. **监控指标**: 启用 InfluxDB 内置监控

---

## 参考链接

- [InfluxDB 官方文档](https://docs.influxdata.com/influxdb/v2.7/)
- [InfluxDB Docker Hub](https://hub.docker.com/_/influxdb)
- [Flux 查询语言](https://docs.influxdata.com/flux/v0.x/)
- [InfluxDB Client Library](https://github.com/influxdata/influxdb-client-csharp)
