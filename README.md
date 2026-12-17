# 山野漫游 · 原境版

从海拔 2,918 米的垭口沿河谷飞向内陆湖，或者走进云杉林，回头看雪峰。

**[下载 Windows 一键安装器 · Aralun-Setup.exe](https://github.com/Daoge622/aralun-explorer/releases/latest/download/Aralun-Setup.exe)**　｜　[查看发行版与校验值](https://github.com/Daoge622/aralun-explorer/releases/latest)

![垭口实机 4K 快照的缩略图](media/pass.jpg)

## 开始漫游

1. 下载上面的 **Aralun-Setup.exe**，双击后点「一键安装」。安装器约 308 KB，会从 GitHub 自动下载并校验约 2.85 GB 的数据。安装期间请预留 8 GB 空间。
2. 点击「进入山野」。以后可从桌面或开始菜单打开，全程离线。需要 64 位 Windows、.NET Framework 4.8 和支持 OpenGL 4.3 的显卡驱动，建议使用 Windows 10 或 11。
3. 按住鼠标左键环顾，用 **WASD** 走到山脊边。按 **G** 飞起来，**E** 升高，**Q** 降低。按 **M** 选一个落点，或按 **← / →** 在 19 个机位间切换。

只需下载一个 EXE。页面上的 ZIP 分卷由安装器读取，无需手动拼接。**Code → Download ZIP** 仅包含仓库文件。网络中断后重新打开安装器，会先校验已下载的分卷。

安装器未用商业代码签名证书签名。请从本仓库的 GitHub Releases 获取安装程序，可对照 [SHA256SUMS.txt](https://github.com/Daoge622/aralun-explorer/releases/latest/download/SHA256SUMS.txt) 核对文件。

## 19 个起点

![19 个机位的实时引擎画面](media/views.jpg)

地图覆盖约 32.256 × 32.256 公里的主要区域。地形、冰川与水面沿用 Blender 原工程的固定网格，共约 4,506 万个三角面。风会吹动草叶，云层和水面也会变化。植被按观看距离分档，远离取景点后地表细节会稀疏。步行沿最高地表移动，可以越过水面与陡坡，树和石头没有独立阻挡碰撞。

| 想做什么 | 操作 |
| --- | --- |
| 从步行切换到航拍 | G 切换，1 至 4 调速，Shift 加速 |
| 恢复原机位 | R 复位，滚轮变焦 |
| 全屏看风景 | F11 全屏，H 隐藏界面 |
| 改变画质 | F2 切换质量，F3 查看帧率，F4 切换内部渲染比例 |
| 细看静止画面 | T 定格并累积 32 次采样，再按 T 恢复动态 |
| 拍摄实时画面 | F9 保存当前分辨率，F10 拍 4K 精修快照，O 打开相册 |
| 对照原作 | P 查看原作 Cycles 静帧，左右键换图，滚轮放大 |
| 用原工程离线渲染 | F12 打开 1080p、4K、8K 选项，J 只保存机位 |
| 查看更多操作 | F1 打开指南，Esc 返回 |

## 画质与设备

实时漫游使用独立编写的材质、体积云、阴影和屏幕空间反射，与原工程的 Cycles 离线渲染会有差异。集成显卡可以缩小窗口，保持 100% 渲染比例，挑好角度后按 F10。

原工程出图需要更多内存，建议 32 GB 以上，条件允许可用 64 GB。可以在笔记本上用 F12 → J 保存机位，把 JSON 拖到另一台已安装软件的电脑上的「山野漫游.exe」打开，再用 F12 出图。8K 是可选设置，完整场景的 8K 渲染尚未实机验证。

## 文件与卸载

安装位置为 `%LOCALAPPDATA%\Programs\AralunExplorer\v1.0.0`。相册、机位和出图日志保存在其中的 `相册` 文件夹。原工程位于 `content\World.blend`，如需编辑，请复制工程与相邻的 `clouds` 文件夹。修改工程不会自动重建漫游网格。

结束渲染并关闭漫游后，可从 Windows 设置中的「已安装的应用」卸载。卸载程序按安装清单核对文件，保留相册、新增文件和修改过的文件。

## 组件

- [安装器源码和构建说明](installer/)。漫游程序的 Python 与 GLSL 源码随完整包提供，位于 `src`。
- 随包 Blender 5.3.1 的版权与许可见 `engine/copyright.txt` 和 `engine/license/`。[对应版本源码](https://download.blender.org/source/blender-5.3.1.tar.xz) · [构建所用修订版](https://projects.blender.org/blender/blender/src/commit/6dba84d904e6)。
- 其他随包组件的许可见 `licenses/`。原工程和图像的公开下载不代表另行授予素材再发行许可。
