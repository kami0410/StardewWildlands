# 2.0.0-beta.3 手册与追踪

在 GameLaunched 时通过可选的 Generic Mod Config Menu API 注册本地配置，默认 F5 开关手册。ShowPaw 同时控制绘制和命中。DiscoveryAlerts 和 AutoTrackOnDiscovery 独立选择，默认均关闭。放弃旧版默认开启的 Tracks 字段，防止旧配置让足迹再次自动出现。TrailGuide 只保存本地目标和单调时钟截止时间，不随存档或网络传输。换图、换目标、过夜、返回标题、重置或保存设置后结束追踪。世界存档及联机协议保持 v7。

# 2.0.0-beta.2 联机伙伴

存档使用 reserve-v7，依次尝试旧版 v6 至 v1。只写入 v7，旧键保留。遇到无法验证的记录停写。Owner 为 0 表示已驯服动物属于房主，其他值对应农场角色的长期多人 ID，可为负数。Keeper 仅标记最近照顾者。旧版成年动物及幼崽不根据 Keeper 转移所有权。Offered 记录开放领养，接手后立即清除。每日照料限制、猎物及星光事件以农场为单位。三只随行上限及接物玩具按 Owner 分组。

客机通过 command-v7 提交操作。主机从 SMAPI 消息取得请求人，检查日期、在线状态、地图、目标、归属、朝向或距离、活动物品和请求序号。主机调整伙伴，回传完整状态和 result-v7。客机只对同序号的成功回执消耗原物品堆。每次只允许一个请求等待答复。超过八秒会请求完整同步。两端背包和模组数据无法原子提交，回执前意外断网或其他模组替换物品堆可能导致扣费未完成。用于互相信任的合作农场。移动增量使用 movement-v7，重新加入先请求全量。

房主模拟所有在线玩家所在地图的发现，按动物主人选择跟随、接物、传送、寻矿及护卫的目标。矿物按地图去重，连携按主人计算。离线召回只影响该玩家的队伍。图集 1920×5440，每格 80×64，脚点 (40,54)。tools/animals.py 输出成年和幼年骨架的像素帧，tools/art.py 编排图集并检查边缘，设施位于第 60 行。运行 python -B tools/art.py 可重建。下文保留各旧版的技术记录。

## 2.0.0-beta.1 技术设计

## 存档、成长与状态

主机按照 reserve-v6、reserve-v5、reserve-v4、reserve-v3、reserve-v2、tiger-v1 的顺序读取。首条存在的记录若版本不符或校验失败，锁定本局，不再向下寻找候选，也不保存。v5 迁移保留角色、出生记录、亲本、窝、技艺、默契、玩具和分工。亲密取信任整除五加两倍默契。尚未发生的成长事件不会因迁移补发。老版本记录留在存档内，回退应恢复升级前的完整备份。

Companions.cs 处理照料者、足迹、田鼠、设施、情绪和星纹。Skills.cs 计算命中效果，FieldSkills.cs 调用游戏行为。减速和破甲维护在当前地点，切图、晨起与退出时清理。攻防继续由主机结算。单人猎豹拾取经过游戏背包容量检查，物品由原版 collect 处理。

## 联机和性能

新增版本 6 消息。客机读档后发送 hello-v6 请求完整状态，主机在客机接入、关键动作、新发现、勋章变化、捕猎及每十次更新时发送完整状态。两次全量之间，movement-v6 传递已变化个体和随行伙伴。客机只接受主机消息，检查序号、重复编号、物种和替换后的完整状态，发现跳号即请求重发。抚摸仍由主机检查位置、玩家、日期和每日额度。各客户端需要相同版本。

每轮模拟缓存通行性和格子占用计数。白天不在场的非随行个体按编号分成五批。矿区集合搜索将临时角色占用和地形分开判断。没有新落点时，同层且脚下安全、至多五格的伙伴保留站位。跨层时继续等待安全落点。

## 资源和渲染

图集 960×2720，每帧 40×32。0–59 行沿用旧角色和鬃毛，60 行放设施、图标和田鼠，61–84 行依次为灰狼、棕熊、赤狐。动作帧 10–13 奔跑，14–16 扑击，17–19 翻滚，20–21 舔毛，22–23 撒娇。绘制移至 World_Sorted，按脚点计算深度，屏幕外精灵跳过绘制。栖息地按原兽窝锚点绘制，使用原版围栏。手册在旧有三页基础上添加成长手记，图鉴分两页，使用同一比例计算按钮和点击位置。

## 1.0 候选版历史设计

下文记录 RC4 的兼容基线。遇到实现差异以上文与源码为准。

## 依赖与边界

- Core 只处理格子、动物、谱系和玩法规则，依赖 .NET 6。Species 记录定义物种参数。物种表见 Species.cs，稳定 ID 绑定出没时段、地图、成年、消耗、产期、活动范围与图集行。
- ModEntry 处理存档和消息，Controls 连接输入与背包，Simulation 查询真实地图和怪物，Presentation 负责动画与手册。Content Patcher 用 Load 提供 Mods/Wildlands.Wildlife/Cats。独立渲染对象没有 FarmAnimal 或 NPC 实例，不注入原版动物、建筑或怪物存档。
- 仅主机修改完整状态。在线客机按 Revision 接收同模组且来源为主机的完整快照。每秒补发，菜单和过场可能延迟。抚摸请求仅传 Id 与 Day，主机从消息获取身份，检查在线农夫、日期、地图、距离、驯化及 PetDay。客机不提交背包变更。退出到标题清空状态和插值缓存。独立客户端联机仍需实测，未支持分屏。
- RC4 优先读取 reserve-v5，缺失时依次查找 reserve-v4、reserve-v3、reserve-v2、tiger-v1。旧版本狩猎无领队信息，迁移后清除活动目标并保留日期。只有单虎记录会读取 tiger-v1 并迁移为 1 号雌虎，默认双杂合。保留年龄、信任、饱食及窝，随行状态会复位。次日恢复、成长和分娩按 DaysPlayed 处理。Saving 只写 v5，保留旧记录。读档异常、未知 schema 或不合法谱系停写。回退应恢复备份，旧格式不会获得后续进度。

## 行为与生态

每秒一次模拟，暂停、主机无法移动和剧情中停止。矿区以外夜间回窝优先。白天随行伙伴优先追猎或护卫，常规状态按随行、越界回窝、退避、趋食、漫游或休息排序。四邻域广度优先搜索每次约 128 格，使用 isTileOnMap、CanItemBePlacedHere 和 isWaterTile 判断。距离按两轴差的最大值。过远或跨图时在主机附近三格内搜索，暂时找不到落点就等待重试。支持 Farm、Forest、Mountain、Town、Beach、BusStop、Backwoods、Mine、Railroad、Woods、Tunnel、IslandSouth、IslandNorth、Desert、SkullCave、MineShaft 和 VolcanoDungeon。矿井攻击仅选择 GreenSlime、Bat，调用 damageMonster 的小范围命中框，重叠怪物可能同时受到伤害。追猎对象为模组自己的鹌鹑，不操作原版环境小动物。

面积调查在五乘五区域内做连通搜索。围场另行检查半径八格内的原版 Fence 与门，避免将树木和建筑误计为围栏。每次配对重新评估。记录永久整数 ID，亲本编号小于子代，倒序遍历祖先，存在共同祖先即禁止配对。怀孕即时预留名额，分娩后清空配偶与到期日。白色和金色基因独立分离，双杂合亲本后代四种表型比例预期 9∶3∶3∶1。出生时生成基因，固定写入存档。

## 图集

原创网格见 tools/art.py。400×1952 PNG，40×32 单帧，脚点 (20,27)。行 0–3 为四种成年毛色，4–7 为幼虎。列 0–5 为待机、侧行两帧、闭眼、睡眠和窝，6–9 为正面和背面两组步行。行 8–55 依次为花豹、雪豹、狮子、美洲豹、猎豹、美洲狮，每种八行。行 56–59 用于成年雄狮。行 60 放抓柱、软垫、鹌鹑、选中标记、三种玩具、爪印及矿石标记。左右镜像，700 毫秒插值。RenderedWorld 叠加绘制存在世界遮挡限制。RenderedHud 绘制可移动的爪印入口。GuideMenu 使用原版 IClickableMenu 和游戏字体绘制双语手册。

## 上游依据

- [SMAPI 事件](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Events)、[数据](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Data)、[联机](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Multiplayer)
- [CP 作者指南](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide.md)
- [参考程序集](https://github.com/StardewModders/mod-reference-assemblies/tree/0141355fecb8536715ecff22f99374b5e632cbed/docs) 与 [构建 Action](https://github.com/Pathoschild/SMAPI-ModBuildWorkflow/tree/c0fffb2a11aa120610f3d0b3e67a3e42f0c9cd8b/add-reference-assemblies)

## RC3 交互与小队

Controls 不注册键盘快捷键。只在点击爪印，或对着两格内的动物或窝触发鼠标右键或手柄交互且原版地块检查通过时处理输入。菜单内按钮使用同一组缩放矩形进行绘制和命中判断。命令按 ID 重新查找当前个体，改名使用原版 NamingMenu。游戏内仍需实测对话、原版交互和其他模组自绘区域。

队伍上限三只。跨图依次选择未占用的落点。捕猎记录唯一 Hunter 编号，避免多只动物重复递减计时或发奖励。接物使用半径五格的连通搜索，找到全部独立落点后才分发。快照记录个人玩具、阶段、落点、倒计时、上次领奖日和默契。夜间、换图、过远或迁窝会清理活动。收益按动物自己的日期和 LastPlay 去重。

## RC4 矿区

使用当前地点运行时类型 MineShaft、VolcanoDungeon 识别动态楼层，入口另认 Mine 和 SkullCave。主机每秒检查 NameOrUniqueName、队员位置和距离。跨图、等待、超过十二格或点集合时，用四邻域搜索半径五格内与玩家连通的空位。可穿过队员占用的搜索节点，不共用落点。矿区使用 isTilePassable、isWaterTile 和 IsTileBlockedBy。等待状态暂不绘制且不工作。进入不支持的地点或在 21 点后离开矿区时归巢。

每次更新重建目标集合，按敌人与主机的距离再按与护卫的距离排序。寻矿以主机为中心按步数搜寻，查验 IsBreakableStone 与原版 QualifiedItemId 白名单，每名寻矿者最多标记一个矿石。标记只用于渲染，不创建物品。换层、换岗、回窝、日切时清除旧标记。v4 升为 v5 时保留队伍、日历和默契，默认护卫。测试仅覆盖模拟地点和格子，真实地图碰撞、矿石 ID、画面和联机需进游戏确认。
