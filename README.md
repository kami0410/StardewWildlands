# Stardew Wildlands · 星露谷：荒野生灵

0.1.0 是首只老虎的可安装测试版。以 Stardew Valley 1.6.15、SMAPI 4.4.0 为编译基线，需要 Content Patcher 2.x 的游戏兼容版本。未完成实机验证，请先备份存档。

![原创图集](content/assets/tiger.png)

## 安装与游玩

解压 dist/StardewWildlands-0.1.0.zip 到游戏 Mods 文件夹。确保 StardewWildlands 和 [CP] Stardew Wildlands 两个目录直接包含各自的 manifest.json。所有联机玩家装相同版本。通过 SMAPI 启动游戏。

1. 主机进入煤矿森林（Cindersap Forest），在玛妮牧场附近寻找幼虎。首次进入时会在横坐标 33–46、纵坐标 17–26 范围内搜索空地。地图改造可能阻止生成。
2. 同地图按 **V** 查看格坐标、日龄、饱食和信任。手持鱼类物品（游戏鱼类分类）在六格内吸引它，三格内按 **K** 投喂。距离按两个坐标差较大者计算。每天限一次，每次消耗一条鱼，增加 25 信任和 35 饱食。每天减少 20 饱食，低于 30 会增加漫游频率，不会饿死。发现满 14 天变为成年体型。
3. 喂满四天后回到自家农场，面朝干燥空地按 **H** 放置或迁移虎窝。按 **F** 切换农场内随行。21 点起回窝休息。每天从窝边开始。按键可在首次运行生成的 config.json 中替换为不同的 SMAPI SButton 名称，重启生效。
4. 客机可以观察和查看状态。照料限主机。暂停、剧情和主机无法移动时 AI 暂停。退出游戏后移除两个文件夹即可停用，未提供清除存档数据的命令。

## 范围

独立模拟与渲染，虎窝是专属领地标记，不占用地块。寻路依赖可放置格，可能无法绕过长障碍或被新建筑挡住，可用 H 迁窝。图层在世界绘制后叠加，树木遮挡可能不准确。首版不含实体围场、繁育、毛色遗传、跨地图随行、战斗和捕猎。联机仅设计为独立客户端，分屏未支持。

## 云端构建

Linux 需要 .NET SDK 6.0.428、Python 3.9+ 和 Git。参考程序集仅编译使用。先在项目根目录执行以下命令。

```bash
git clone https://github.com/StardewModders/mod-reference-assemblies.git .refs
git -C .refs checkout 0141355fecb8536715ecff22f99374b5e632cbed
GamePath="$PWD/.refs" bash tools/build.sh
```

脚本依次执行 Release 编译、无游戏依赖的可执行测试、语言与资源校验、双目录 ZIP 打包及回读。只有退出码为 0 才使用 dist 产物。测试由 dotnet run 执行。图集由本项目原创像素网格生成，已纳入版本管理，仅重新生成需要 Pillow 和 python3 tools/art.py。

GitHub Actions 在 push、pull_request 或手动运行时调用同一脚本，用 Pathoschild 的 add-reference-assemblies 获取固定版本引用。下载 Actions 制品后先解开外层归档，再使用其中的安装 ZIP。

[技术设计](docs/architecture.md) · [路线图](ROADMAP.md) · [实机清单](docs/playtest.md)

## English quick start

Install SMAPI 4.4.0 and a compatible Content Patcher 2.x on Stardew Valley 1.6.15. Back up your save. Extract both folders into Mods. This prototype has not been tested in game. As host, enter Cindersap Forest near the ranch. Press V to inspect, hold a fish and press K within three tiles once a day. After four meals face clear ground on the farm and press H to place or move the den. F toggles farm following before 9 PM. Farmhands can watch and inspect. All players need both folders.
