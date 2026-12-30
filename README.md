# 片场爆破鸭 · Foley Rescue 2.0

**一发大炮，两只小鸭，三条飞行路线。** 让替身鸭冲进片场，撞开红笼，把小鸭们全带出来。要是只差一点，拉回时间线，在半空补一枚拳套，让这一发拐个弯。

[下载 Windows x64 游戏（23.8 MiB）](https://github.com/UserHUADF/foley-rescue/raw/refs/heads/main/release/FoleyRescue.exe) · [观看 38 秒实机集锦](https://github.com/UserHUADF/foley-rescue/raw/refs/heads/main/release/Showreel.mp4) · [完整玩法和快捷键](玩法说明.txt)

![第 7 关「分头行动」里，替身鸭刚刚一分为三，正飞向钢板两侧的笼子](release/Play.png)

## 先试一发

1. 下载并双击 `FoleyRescue.exe`，选择「开始营救」。在大炮右上方按住鼠标左键，沿白色抛物线瞄准金胶片和红笼，松手发射。指针离炮口越远，力度越大。
2. 飞行中点击空白处定格。拖动下方时间线倒带，找个地方放贴纸，再按空格继续。拳套改变方向，爆破音引爆红桶，分身鸭分三路，穿墙音能穿过钢板和锯片。
3. 救出所有小鸭就能过关。收齐金胶片、在限额内触发贴纸，各多得一颗星。没有节拍判定，可以停下来慢慢想。

想直接试试上图的玩法，在「挑选关卡」里打开第 7 关。把分身贴纸放在锯片前方的飞行路线上，让两只分身分别撞向上、下两桶炸药。

| 操作 | 效果 |
| --- | --- |
| 左键拖动、右键 | 瞄准或移动贴纸、取消或收回贴纸 |
| 空格、Z、方向键左右 | 定格或继续、倒带、前后查看已拍画面 |
| 1 至 4、滚轮 | 选择贴纸、调整拳套方向 |
| R、Backspace、H | 重新瞄准、清场、提示参考点 |
| Tab、F11、M | 切换速度、全屏、静音 |

## 还能拍些什么

- **四个片场，共 32 关。** 在日落片场点燃连环爆炸，穿过幽灵剧院的传送门，到沉船里体验低重力，最后上天台拍夜戏。所有关卡均可直接进入，收集 96 颗星，解锁头盔。
- **随机片场。** 游戏会先模拟一条可行路线。喜欢的布局可以收藏到空闲的自建片场。
- **自建片场。** 八个存档位、十种道具。拖动发射台调整起点，旋转或拉长横梁，设置贴纸数量，随时试拍。可用 `.duck` 文件与朋友交换关卡。
- **回放和影片。** 自动保存每关最佳录像。在结算页按 P 回放，按 E 导出带声音的 720p、30 帧 MP4。上面的集锦由游戏引擎按预设操作重演第 1、7、9、23、29、32 关生成，包含解法。

![游戏主菜单](release/Title.png)

## 运行环境和存档

适用于 Windows 10 / 11 x64，使用 .NET Framework 4.8 或更高的 4.x 版本。游戏是单个未签名的桌面程序，美术和音频已内嵌，支持离线运行。导出影片使用 Windows Media Foundation，需要系统支持 H.264 和 AAC。

进度保存在 `%LOCALAPPDATA%\FoleyDuck\director.bin`，上一份存档以 `.bak` 结尾。转移进度前请退出游戏，复制这两个文件到新电脑的同一路径。

## 从源码构建

在仓库根目录打开 Windows PowerShell。构建脚本调用系统自带的 64 位 .NET Framework C# 编译器，使用 WPF 绘图和 WinMM 音频，无需 NuGet 或外部游戏引擎。

```powershell
.\build.ps1
.\build\FoleyRescue.exe
```

### 验证关卡和回放

```powershell
.\build.ps1 -Check
.\build\test.exe test
```

测试会读取 [32 条三星路线](qa/routes)，检查碰撞和倒带重演、路线微调后的容错、360 个随机片场、输入、编辑器、存档备份和取消导出。测试使用独立数据，不会写入玩家存档。

以下命令可分别重拍截图和实机集锦。输出位于 `qa/pics` 和 `qa/feature.mp4`。

```powershell
.\build\test.exe shots
.\build\test.exe movie
```

[物理模拟](src/Physics.cs) · [倒带与回放](src/Timeline.cs) · [手工关卡](src/Levels.cs) · [随机片场](src/Shuffle.cs) · [美术和声音制作记录](ARTWORK.md)
