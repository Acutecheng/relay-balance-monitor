# 中转站余额

Windows 桌面余额查询工具，使用 C# 和 Windows Forms 编写。可以同时管理多个站点，手动或定时刷新余额，在系统托盘中查看最多三个站点，并在下次启动时显示上次成功查询的余额。

## 从源码构建

在装有 .NET Framework 4.x 的 Windows 上双击 `source\build.cmd`。构建成功后，打开 `dist\RelayBalance.exe` 即可运行。

## 首次使用

添加站点，输入自己的站点地址和访问令牌，按需填写用户 ID，然后查询余额。可以在托盘菜单中选择要展示的站点。

站点配置、访问令牌和余额快照保存在当前 Windows 用户的 `%APPDATA%\ZhongzhuanBalance\config.json`。该文件包含明文凭据，请勿分享或提交到版本库。
