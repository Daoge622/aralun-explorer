# Windows 安装器

本目录包含山野漫游 v1.0.0 的安装器源码。直接使用请到 [Releases](https://github.com/Daoge622/aralun-explorer/releases) 下载 Aralun-Setup.exe。

## 构建

在安装了 .NET Framework 4.8 的 64 位 Windows 电脑上，保留仓库中的 `media` 和 `installer` 目录。使用 PowerShell 在仓库根目录运行 `& .\installer\Build.ps1`。产物位于 `installer\Aralun-Setup.exe`。本地编译的时间戳和程序标识可能不同，下载官方发行文件时请核对相应版本的 SHA256SUMS.txt。

## 安装流程

安装器内嵌分卷清单，只读取该版本的固定 GitHub Release 地址。先复用已校验的本地缓存或与安装器放在一起的同名分卷，再从 GitHub 获取缺失分卷。每个分卷和组合后的 ZIP 都以 SHA-256 核验。解包先写入同盘临时目录，校验并展开成功后再移到正式路径。

快捷方式属于当前用户。卸载入口写在当前用户的 Windows 已安装应用列表中。卸载时比对安装清单和文件哈希，移除未修改的程序文件，保留相册、用户新增文件和修改过的文件。
