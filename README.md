# 中转站余额

在 Windows 系统托盘查看多个 API 中转站的余额。主窗口显示每个站点的查询结果，托盘菜单可以固定最多三个常用站点。

**[下载 Windows 桌面版（RelayBalance.exe）](https://github.com/Acutecheng/relay-balance-monitor/releases/latest/download/RelayBalance.exe)** · [所有版本与文件校验值](https://github.com/Acutecheng/relay-balance-monitor/releases)

下载后双击运行。运行环境为 Windows 和 .NET Framework 4.x。

## 第一次查询

1. 打开主窗口，点击 **＋ 添加站点**，填写自己的站点地址和凭据。显示名称可留空，程序会用域名标识站点。
2. 按下表选择认证方式，点击 **查当前**。添加多个站点后，点击 **全部查询** 即可一起刷新。
3. 右键系统托盘图标，打开 **选择展示站点…**。自动模式按站点顺序展示前 3 个成功查到余额的站点，也可以手动勾选。

| 站点提供的接口 | 认证方式 | 填写内容 |
| --- | --- | --- |
| sub2api 的 `/v1/usage` | API Key | 站点签发的 API Key |
| New-API / One-API 的 `/api/user/self` | New-API 令牌 | 用户访问令牌，以及站点要求的用户 ID |
| 兼容的 `/v1/dashboard/billing/` 账单接口 | 自动识别 | 有权读取该站点账单的凭据 |

站点需开放相应的余额接口。遇到认证失败时，先核对令牌类型和用户 ID；能够调用模型的密钥不一定有权查询账户余额。

## 刷新与提醒

- **启动时刷新**：启动后可以先查看上次成功查询的余额，再刷新全部站点。查看更新时间可区分上次记录和本次结果。
- **定时刷新与低余额提醒**：在 **设置** 中调整刷新间隔和预警阈值。需要单独设置的站点，可在 **更多站点设置** 中取消 **统一使用全局设置**。
- **托盘运行**：启用关闭到托盘后，关闭主窗口会继续监控。要结束程序，右键托盘图标，选择 **退出**。

## 个人数据保存在本机

站点地址、访问令牌和最近一次成功查询的余额保存在当前 Windows 用户的 `%APPDATA%\ZhongzhuanBalance\config.json`。访问令牌以明文保存，查询时会发送给你填写的站点。反馈问题时可以提供认证方式、HTTP 状态码和错误提示，请隐去站点地址、令牌、用户 ID 和余额。

## 从源码构建

在装有 .NET Framework 4.x 编译器的 Windows 上克隆仓库，然后从仓库根目录运行下面的命令。构建脚本会调用系统自带的 C# 编译器，引用 Windows Forms 程序集并嵌入图标。

```bat
source\build.cmd
```

生成的程序位于 `dist\RelayBalance.exe`。主程序源码、应用清单、图标和构建脚本均位于 [source](source/) 目录。
