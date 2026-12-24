# 设计决策 001 · 首只老虎
由主机持有一份按存档保存的生物记录。Core 只处理物种、日历、饱食、信任、成长与格子决策。Mod 将 SMAPI 事件转换成输入，调用游戏碰撞查询，负责交互、插值、贴图、存档和广播。Content Patcher 用 Load 注册独立纹理，避免覆盖原版资源。渲染实体没有 FarmAnimal、NPC 或地图对象实例，不进入原版序列化，不阻挡玩家，也不参与原版碰撞与战斗。

首版只有一只，物种定义使用稳定 ID。发现前不创建存档记录。驯化永久保留，家园由玩家在农场指定，巢穴是非阻挡标记。只在同地点做局部寻路。客机只接收主机快照，投喂与家园命令限主机，避免跨背包扣物竞态。未来多只动物需将 v1 单记录迁移为按个体 ID 索引的集合，另存亲本、基因和栖息地引用，再实现多主人的命令校验。

## 依据
- [SMAPI 事件](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Events)、[存档](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Data)、[联机](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Multiplayer)
- [CP 作者指南](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide.md)
- [参考程序集](https://github.com/StardewModders/mod-reference-assemblies/tree/0141355fecb8536715ecff22f99374b5e632cbed/docs) 与 [构建 Action](https://github.com/Pathoschild/SMAPI-ModBuildWorkflow/tree/c0fffb2a11aa120610f3d0b3e67a3e42f0c9cd8b/add-reference-assemblies)

## 运行时契约

- SaveLoaded 读取 tiger-v1。包含 Version、SpeciesId、Position、Anchor、Settled、Following、Trust、Fullness、Day、LastFed、Age、Action、FacingLeft。缺记录时等待发现。未知版本、物种或读取异常时锁定本次会话。Saving 只写已发现的有效记录。DayStarted 按 DaysPlayed 差额推进，重复日期无效。ReturnedToTitle 清空引用。
- OneSecondUpdateTicked 在主机世界可行动时决策。夜间归巢优先，其后依次为随行、越界返回、避让、趋食、漫游或待机。目标移动用四邻域广度优先搜索，每次约 128 个格子的预算，远距离取已搜索区域中更近的一步。漫游半径五格。地图查询使用 isTileOnMap、CanItemBePlacedHere 和 isWaterTile，不等价于原生角色寻路。
- 客机只接受同模组、同版本模型、主机编号的消息。主机在交互、位置改变、入场、日切或每 300 tick 补发全量。没有断线队列，客机入场时漏收的快照需要等待主机恢复模拟。逻辑测试以 System.Text.Json 模拟快照，不覆盖 SMAPI 实际序列化或网络。
- RenderedWorld 读取 Mods/Wildlands.Wildlife/Tiger。单排 6 帧，每帧 40×32，脚点 (20,27)，从左到右为待机、步行 A/B、闭眼进食、睡眠、窝。移动插值 700 毫秒，方向由左右镜像处理。原创网格和色盘见 tools/art.py，无其他模组素材。
