# Stardew Wildlands · 星露谷：荒野生灵

**1.0.0-rc.1 · 老虎篇**　候选测试版，尚未完成游戏内验收。请使用备份存档。

![原创虎群、动作与栖息地像素图集](content/assets/tiger.png)

## 安装

以 Stardew Valley 1.6.15 和 SMAPI 4.4.0 为编译基线。安装兼容的 Content Patcher 2.x。退出游戏，升级时先移走旧版两个目录，保留自定义 config.json。把 StardewWildlands-1.0.0-rc.1.zip 解压到 Mods，确认 StardewWildlands 和 [CP] Stardew Wildlands 目录各自包含 manifest.json。所有玩家安装相同版本。

主机启动 SMAPI，进入煤矿森林玛妮牧场附近。按 V 查看虎群手册。N 循环选择个体，头顶金色标记指示目标。手册不暂停时间。按键可在首次运行生成的 config.json 中修改。

|按键|作用|
|---|---|
|V / N|开关手册、切换当前个体。选中后再进行操作|
|K|手持一条鱼，在三格内投喂。每只每天一次|
|H|满信任后，在农场面朝空地为选中的老虎放窝或迁窝|
|G|两格内抚摸已驯服的老虎，恢复 15 体力。所有玩家共享每天一次的额度|
|U|站在窝三格内，手持木材装抓柱或纤维铺软垫，每项消耗一个对应物品|
|I|在窝三格内发起繁育，自动匹配附近符合条件的最近伴侣|
|F|在同一地图让已定居、未怀孕的老虎随行或回窝。只带一只|
|Y|在煤矿森林发起鹌鹑追猎，每天一次，成功后地面掉落一枚普通蛋|

### 个体与性格

初始名字随语言变化，编号永久不变。主机用 N 选中已驯服老虎后，在 SMAPI 控制台输入 `wildlands_name 小满` 自定义名字。限十二个汉字、字母、数字或空格。只输入 `wildlands_name` 可恢复默认。沉稳虎使用标准行为，好奇虎能在八格内闻到鱼，害羞虎会提前一格退避，好动虎更频繁地探索。虎崽出生时随机获得性格。

### 从幼虎到家族

- 晚上九点前进入森林。幼虎在原版地图坐标 X 33–46、Y 17–26 范围内寻找出生点。空手靠近会惊动它，持鱼在六格内吸引。投喂增加 25 信任和 35 饱食，隔天减少 20 饱食。连续或间隔四次投喂即可驯化。饥饿增加漫游频率，信任不会倒退。
- 发现满 14 天成年。上只野虎被发现至少五天、所有老虎已安家且有空位时可回森林寻找下一只。最多发现四只无亲缘野虎，雌雄交替。最多八只，包含未出生幼崽。
- 放窝需以窝为中心的 5×5 区域至少十格连通空地，窝间距至少三格。配对需双方成年、已安家、停止随行、饱食至少 60，各有两件设施及至少十六格连通空地，两窝距离不超过十二格。禁止同血缘配对。产期五天，双窝都有围栏时四天，双方从配对日起休养十二天。使用原版围栏和关上的门包围至少十六格内部空间，内侧最远距窝不超过八格。手册会显示“围场”。
- 幼崽先与母虎共窝，按 N 选中后用 H 分窝。手册列出双亲编号，0 代表野生来源。W 和 G 分别为白色、金色隐性等位基因数。各有两份时表达，形成琥珀、雪白、金黄、珍珠四种外观。首对野虎均为双杂合。
- 成年随行虎饱食至少 20、体力至少 10 时能追猎和护卫。捕猎限时 25 次模拟更新，成功增加 25 饱食。矿井中自动追击玩家五格内的史莱姆和蝙蝠。成功行动消耗 10 体力，冷却三次更新，每五次提升一级，最高五级。设置 Guard 为 false 关闭护卫。
- 每日恢复体力，前一日饱食低于 30 时只恢复 20，否则恢复 60。晚上九点归巢。进入非支持地点也会回窝。联机照料与背包扣物由主机负责，客机可查看手册及抚摸。分屏未支持。

### 已知限制

虎窝和设施是独立渲染的非阻挡物，原版围栏可限制行动。树木遮挡、改图出生点、矿井换层、联机重连和 CP 加载均需实机测试。绕路搜索有上限，随行过远会传送靠近。没有引入其他物种。升级时读取 0.1 的旧记录并在保存时另写 v2，降级不会回写进度。回退请恢复整份备份。停用可移除两个目录。

## English guide

Back up your save. Install SMAPI 4.4.0, compatible Content Patcher 2.x and both ZIP folders on every client for Stardew Valley 1.6.15. This release candidate has not been playtested. Find a cub by the ranch in Cindersap Forest before 9 PM. V opens the field guide, N cycles tigers. Hold fish and press K within three tiles on four days. Press H facing an open farm tile to place or move a den. G pets a tame tiger once daily, including farmhands. Other actions require the host.

Use the host SMAPI console command `wildlands_name Maple` to rename the selected tame tiger. Omit the name to reset. Curious tigers detect fish at eight tiles, shy ones retreat earlier, and active ones explore more often.

Allow five days between discoveries and settle all tigers before finding another. At most four founders and eight tigers including pregnancies. Adults mature at 14 days. Press U near each den with wood and then fiber. Keep 16 connected open tiles in each 5×5 area. Press I to pair unrelated, well-fed (60+), opposite-sex adults at home within 12 tiles. Birth takes five days or four in closed pens. Use N then H to move a cub out. W and G count recessive alleles. F toggles a single companion. Adults with 20 food and 10 energy can track quail (Y in the forest) or attack nearby slimes and bats in mine shafts. Set Guard to false to disable combat. Return home at 9 PM.

## 构建

Linux 需要 .NET SDK 6.0.428、Python 3.9+ 和 Git。参考程序集仅供编译。

```bash
git clone https://github.com/StardewModders/mod-reference-assemblies.git .refs
git -C .refs checkout 0141355fecb8536715ecff22f99374b5e632cbed
GamePath="$PWD/.refs" bash tools/build.sh
```

脚本执行 Release 编译、无游戏依赖的逻辑测试、语言及资源校验、安装 ZIP 打包与回读。只使用退出码为 0 的当次产物。图集已纳入版本管理，重新生成才需要 Pillow 和 python3 tools/art.py。GitHub Actions 在 push、pull_request 和手动运行时调用同一脚本。下载制品后解开外层归档再用内部安装 ZIP。

[技术设计](docs/architecture.md) · [路线图](ROADMAP.md) · [实机清单](docs/playtest.md) · [MIT](LICENSE)
