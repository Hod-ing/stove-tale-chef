# stove-tale-chef
《灶台物语 —— 从厨房小白到大厨》是一款用 Unity 制作的 3D 田园烹饪游戏。米团在农舍接下村民委托，亲手备料、掌握火候、交付菜肴，最后为全村的长桌宴掌勺。

**v19**　按 J 查看委托，点带我去找可指路。前九份主线委托各升一级，2 到 10 级可在等级奖励里分别领一次金币。两套新客人、六种造型，重做矿洞、菜品、村庄地图和湖瀑，修复小猪带路时无法喂食。

**v18**　Tab → 村庄生活 → 成长手册。六项技能各练习 3、9、20 次升级。八个成就分别领奖，厨房装饰买过后可免费收起重摆。

**v17**　找到深林遗迹的手稿后，靠近石拱进入旧矿洞。从亮点向相邻格开凿，用铁矿和水晶制作长明灯和编织鱼线。栈桥蓄力可选浅滩、湖湾、深水，图鉴增加各鱼种上钩次数。

**v16**　Tab → 村庄生活 → 四季农历。每季三天，当季作物浇水后生长快四成，收获有空位时额外增产。可安装自动灌溉，冬雪不能代替浇水。七只家畜可以分别起名、梳毛，鸡群共用鸡窝。

**v15**　Tab → 村庄生活 → 街坊来信接受送货，按指引找到收件人，当天送达。中午前送到多得 8 金。好感满 6，萝卜婶帮你增产、阿鲤缩短等鱼时间、铜扣给九折。

**v14**　Tab → 庭院餐厅 → 今日菜单，可定价、下架、推荐和查看销量。改价只影响新点单，等位上限三人。打烊后可增加第四桌或雇人接单清桌。

**v13**　灶台和研发页可用数字 1–3 或右侧按钮调味，选对加 6 分。预测成品随火候变化，托盘、餐桌和长桌宴按实际选择摆盘。

**v12**　铁锅开局自带，第一次交付后获得钓竿。两件工具不占背包容量，去手册的升级工坊改良。旧档重复工具按原价补偿一次。修正弯腰时的帽饰、持物姿势和缺盐指引。

**v19 快速开始**　在屋前找头顶金色感叹号的萝卜婶，按 **E** 交谈。站稳并面向她，看到「空格 / E」时也可以按空格交谈。点「听听委托」，读完再选「接下委托」。按 **J** 看下一步，按 **B** 整理背包，按 **R** 查看已学菜谱。按 **M** 打开地图，按 **Tab** 查看村庄手册和庆典。详见[十章试玩指南](新版试玩指南.md)。

**F1** 随时查看探索、物品、做菜与垂钓的操作说明，进入「操作设置」可改键、切换奔跑模式和反转鼠标 Y 轴。关闭智能互动或交互提示后，探索时跳跃键只负责起跳。操作设置由本机的三个存档共用。

组员：陈宣邑 1240280044、娄钰鑫 1240280047

## 场景与模型

用 Unity `2022.3.62f3c1` 打开仓库根目录。当前构建入口是 [HarvestFarm](Assets/Scenes/HarvestFarm.unity)。[FarmKitchen](Assets/Scenes/FarmKitchen.unity) 和 [ForestValley](Assets/Scenes/ForestValley.unity) 是编辑器合并室内、森林和替换厨房物件时使用的源场景。两者保留在工程中，无需加入构建列表。

| 目录 | 用途 |
| --- | --- |
| [Models/Animals](Assets/Models/Animals) | 五种动物的高精度源文件、原始动画和贴图。小猪的 `PigLocomotion.controller` 保留作素材参考。 |
| [Resources/Pasture](Assets/Resources/Pasture) | 农场运行时使用的轻量骨骼模型、眼睛与毛色材质、鸡舍、草料架、木栏、厨余桶、湖鱼、林地蘑菇、宝箱和果核发射器。 |
| [Models/Characters](Assets/Models/Characters) | 萝卜婶、铜扣、阿鲤的源模型和贴图，以及绿裙、黄裙两个备用角色。村民运行时材质仍引用此处的贴图。 |
| [Resources/Villagers](Assets/Resources/Villagers) | 游戏按角色加载的轻量版村民模型、材质和着色器。萝卜婶对应 `Aunt`，铜扣对应 `Merchant`，阿鲤对应 `Fisher`。 |
| [Models/KitchenItems](Assets/Models/KitchenItems) | 64 个物件模型，包含现有钓竿。编辑器工具按此目录和文件名加载。 |
| [Models/Fishing](Assets/Models/Fishing) | 单独保留的高精度鱼竿和配套贴图，供后续精简或替换。 |

模型和贴图移动时一并保留对应的 `.meta`。每个模型保留一套源文件，金属度、粗糙度和打包的材质参数贴图使用线性颜色空间。备用高精度模型放在 `Resources` 外，接入场景前先检查面数和材质。

[剧情与玩法补充](灶台物语-剧情与玩法补充.md) 记录剧情和玩法设计。前四章的基础烹饪流程见[灶台与交付试玩指南](灶台与交付试玩指南.md)，后续内容以[十章试玩指南](新版试玩指南.md)为准。

## 进度和区域

| 等级 | 可探索范围 | 本章委托 |
| --- | --- | --- |
| 1 | 农舍、庭院和菜园 | 萝卜婶的盐炒萝卜 |
| 2 | 新增湖畔栈桥和牧场 | 阿鲤的清汤鱼 |
| 3 | 新增南林，开放采菇和寻宝 | 铜扣的鲜奶蒸蛋 |
| 4 | 新增深林，野猪会主动追击 | 萝卜婶的山菌炖肉 |
| 5–6 | 庭院餐厅与工坊 | 营业、升级和口碑 |
| 7–8 | 研发和庆典 | 自定招牌、任选比赛 |
| 9–10 | 餐厅与全村长桌宴 | 招待评论家、三道菜开席 |

经营、研发和部分庆典从第二级就可以体验。每章先找头顶有感叹号的村民接任务。完成前四章的旧存档在第一档继续第五章。全村长桌宴结束后按 **J** 查看进度、回看授勋，继续自由经营。

[VillageLife](Assets/Scripts/VillageLife.cs) 保留餐桌、研发、时钟、鱼类纪录、动物、林中机关、家具、庆典及后六章状态。第一档沿用旧键名，其余两档独立保存。新增模型由运行时按需放置在 HarvestFarm 场景中，位置与互动见各个 FarmInterface 分文件。

[版本开发计划](开发计划.md)

## 工程检查

- [FarmControls](Assets/Scripts/FarmControls.cs) 管理键位、冲突检测与本机偏好。[Focus](Assets/Scripts/FarmInterface.Focus.cs) 只响应一个现场目标。[BagActions](Assets/Scripts/FarmInterface.BagActions.cs) 用同一份库存管理分组、快捷栏与食用。
- [KitchenOrders](Assets/Scripts/KitchenOrders.cs) 处理菜谱解锁、火候结算和交付。[Interaction](Assets/Scripts/FarmInterface.Interaction.cs) 统一现场交互，[Belt](Assets/Scripts/FarmInterface.Belt.cs) 管理背包顺序和快捷栏，[Trail](Assets/Scripts/FarmInterface.Trail.cs) 管理区域和林地事件。
- 在编辑模式选择 `Tools → Kitchen Story` 下的 `Check inventory and artwork` 和 `Check kitchen orders`，检查物品分组和清洗状态、键位冲突、智能互动条件、区域等级、配方与任务。
- [FarmWildlife](Assets/Scripts/FarmWildlife.cs) 在 `HarvestFarm` 运行时放置动物和配套设施。调整位置时，同时检查活动范围、木栏间距和通道。
- [PastureAnimal](Assets/Scripts/PastureAnimal.cs) 控制停留、转向、避让和觅食。[AnimalPose](Assets/Scripts/AnimalPose.cs) 根据步距与地形驱动骨骼，处理落脚、啄食、眨眼和甩尾。
- 退出 Play 模式后，在 Unity 选择 `Tools → Kitchen Story → Check pasture and wildlife`。检查在独立预览场景中模拟 1,800 帧，验证数量、材质、活动边界、动物间距、设施碰撞、野猪避让、追击和返回领地。
