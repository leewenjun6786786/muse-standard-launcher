# MuseStandardLauncher（中文说明）

修复：**Windows 使用内置 Administrator 账户时，Muse for Windows 的电脑控制（Computer Use）和文件访问失效、设置开关消失。**

## 问题

用内置 `Administrator` 账户登录 Windows 时，所有进程默认都以管理员权限（高完整性级别）运行，包括 Muse。而 Muse 自身以管理员身份运行时，它的电脑控制、窗口列表、截图、文件访问等功能会被禁用，设置里的开关也会消失或点不动。

## 修复原理

`MuseStandard.exe` 是一个小巧的降权启动器：

1. 取当前进程的管理员令牌，用 `CreateRestrictedToken`（LUA_TOKEN）生成过滤掉管理员组和特权的**受限令牌**；
2. 把令牌完整性级别设为 **Medium（普通权限）**，并修正默认访问控制列表，使新对象归属用户本人 SID；
3. 严格验证新令牌确为普通权限（Medium、未提权、管理员组未启用、无 UIAccess），验证不过就拒绝启动；
4. 以受限令牌重新拉起自己，再通过系统接口激活 Muse 应用，于是 Muse 以普通权限运行，电脑控制恢复。

全程不修改任何文件、注册表或系统权限，只影响新进程的令牌。

## 使用方法

1. 编译 `MuseStandard.exe`（见下），放到固定位置，如 `%LOCALAPPDATA%\MuseStandardLauncher\`；
2. 运行 `Create-Shortcut.ps1` 在桌面生成快捷方式（或手动建一个指向该 exe 的快捷方式）；
3. 若 Muse 已开机自启，先从系统托盘退出它；
4. 双击快捷方式启动 Muse。若仍有管理员权限的 Muse 在后台运行，启动器会弹窗提示。

运行 `MuseStandard.exe --check` 可只验证令牌生成、不启动 Muse，结果写在同目录 `check.txt`。

## 编译

需要 Windows 自带的 .NET Framework C# 编译器：

```bat
build.bat
```

## 说明

- Muse 应用通过其公开的商店包 ID（`Facebook.Muse_8xx8rvfyw5nnt!App`）激活；若 Meta 更改包 ID，改 `MuseActivation.Launch()` 一行即可。
- 本启动器只降低自身权限，从不提权。
- 已在 Windows 10 22H2 + Muse for Windows 6.33.x + 内置 Administrator 账户下实测通过。

## 许可证

MIT

---

*独立社区项目，与 Meta 无关，未获 Meta 背书或支持。「Muse」是 Meta 的产品；本启动器仅调整官方应用的启动权限级别。*
