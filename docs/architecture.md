# 设计决策 001 · 首只老虎
由主机持有一份按存档保存的生物记录。Core 只处理物种、日历、饱食、信任、成长与格子决策。Mod 将 SMAPI 事件转换成输入，调用游戏碰撞查询，负责交互、插值、贴图、存档和广播。Content Patcher 用 Load 注册独立纹理，避免覆盖原版资源。渲染实体没有 FarmAnimal、NPC 或地图对象实例，不进入原版序列化，不阻挡玩家，也不参与原版碰撞与战斗。

首版只有一只，物种定义使用稳定 ID。发现前不创建存档记录。驯化永久保留，家园由玩家在农场指定，巢穴是非阻挡标记。只在同地点做局部寻路。客机只接收主机快照，投喂与家园命令限主机，避免跨背包扣物竞态。未来多只动物需将 v1 单记录迁移为按个体 ID 索引的集合，另存亲本、基因和栖息地引用，再实现多主人的命令校验。

## 依据
- [SMAPI 事件](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Events)、[存档](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Data)、[联机](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Multiplayer)
- [CP 作者指南](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide.md)
- [参考程序集](https://github.com/StardewModders/mod-reference-assemblies/tree/0141355fecb8536715ecff22f99374b5e632cbed/docs) 与 [构建 Action](https://github.com/Pathoschild/SMAPI-ModBuildWorkflow/tree/c0fffb2a11aa120610f3d0b3e67a3e42f0c9cd8b/add-reference-assemblies)
