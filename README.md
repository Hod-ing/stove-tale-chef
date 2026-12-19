# stove-tale-chef
《灶台物语 —— 从厨房小白到大厨》是一款用 Unity 制作的 3D 田园烹饪游戏。米团在农舍接下村民委托，亲手备料、掌握火候、交付菜肴，最后为全村的长桌宴掌勺。

## v21 试玩

Windows 64 位请完整解压 `KitchenStory-v21-Windows-x64.zip` 后运行 `KitchenStory.exe`。macOS 打开 `KitchenStory-v21.app`。发布包放在本地 Builds，仓库保留 Unity 工程。

- 在主菜单选「课堂演示」直接试玩开店、庆典、矿洞或长桌宴。演示使用单独的存档，返回主菜单后恢复原来选择的正式存档。
- 按 **J** 查看当前委托、领取等级金币、升级工具或报名活动。完成庆典剧情和长桌宴后仍可报名。按 **Tab** 也能找到「活动报名」。子页点左上角「返回」或按 **Esc** 回上一级。右上角 × 关闭整组菜单。
- 村民、点单客人和宴席都有中文对白。「设置」里有独立的人物音量。村民对话支持重听和快速显示全文。
- 研发新菜前按 **R** 查备料步骤。盐炒萝卜可以用普通、良好或完美品质交付，餐厅同一道菜的双份订单可以搭配不同品质。
- 一级可沿水井和鸡舍之间的小路通行，二级可进入牧场。三级到南林后按 **M** 打开「林中手记」，看点灯顺序和木箱位置。

**从头开始**　在屋前找头顶金色感叹号的萝卜婶，按 **E** 交谈。站稳并面向她，看到「空格 / E」时也可以按空格交谈。点「听听委托」，读完再选「接下委托」。按 **J** 看下一步，按 **B** 整理背包，按 **R** 查看已学菜谱。按 **M** 打开地图，按 **Tab** 查看村庄手册和庆典。详见[十章试玩指南](新版试玩指南.md)。

**F1** 随时查看探索、物品、做菜与垂钓的操作说明，进入「操作设置」可改键、切换奔跑模式和反转鼠标 Y 轴。关闭智能互动或交互提示后，探索时跳跃键只负责起跳。操作设置由本机的三个存档共用。

组员：陈宣邑 1240280044、娄钰鑫 1240280047

## 场景与模型

用 Unity `2022.3.62f3c1` 打开仓库根目录。当前构建入口是 [HarvestFarm](Assets/Scenes/HarvestFarm.unity)。[FarmKitchen](Assets/Scenes/FarmKitchen.unity) 和 [ForestValley](Assets/Scenes/ForestValley.unity) 是编辑器合并室内、森林和替换厨房物件时使用的源场景。两者保留在工程中，无需加入构建列表。

| 目录 | 用途 |
| --- | --- |
| [Models/Animals](Assets/Models/Animals) | 五种动物的高精度源文件、原始动画和贴图。小猪的 `PigLocomotion.controller` 保留作素材参考。 |
| [Resources/Pasture](Assets/Resources/Pasture) | 农场运行时使用的轻量骨骼模型、眼睛与毛色材质、鸡舍、草料架、木栏、厨余桶、湖鱼、林地蘑菇、宝箱和果核发射器。 |
| [Models/Characters](Assets/Models/Characters) | 萝卜婶、铜扣、阿鲤的源模型和贴图，以及餐厅客人使用的绿裙、黄裙两个基础角色。村民运行时材质仍引用此处的贴图。 |
| [Resources/Villagers](Assets/Resources/Villagers) | 游戏按角色加载的轻量版村民模型、材质和着色器。萝卜婶对应 `Aunt`，铜扣对应 `Merchant`，阿鲤对应 `Fisher`。餐厅用 `Sage` 和 `Honey` 搭配帽子、配色和体型做了六位客人。 |
| [GardenCabbage](Assets/Scripts/GardenCabbage.cs) 和 [CabbageLeaf](Assets/Resources/CabbageLeaf.shader) | 菜畦卷心菜分为幼苗、生长期和结球期，共享叶片网格与双面材质。 |
| [Resources/Voices](Assets/Resources/Voices) | 46 条单声道中文语音。角色、字幕和文件名见 [VillageLines](Assets/Scripts/VillageLines.cs)。 |
| [LakeCurrent.shader](Assets/Resources/LakeCurrent.shader) | [OrchardLake](Assets/Scripts/OrchardLake.cs) 运行时生成湖面、瀑布、岩壁与岩隙灌丛，用流动着色器表现水纹。 |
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

## 对白资源

用 [Qwen3-TTS VoiceDesign](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign) 设计九位角色的合成音色，再用 [Qwen3-TTS Base](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-Base) 参考本项目已合成的同角色首句，在开发机上离线合成其余对白，导出为 24 kHz Ogg Vorbis。游戏仅加载语音文件。角色年龄是配音设计参考。萝卜婶用成熟温和的女声，铜扣用低沉的男声，阿鲤的语速更快。青禾、小棠、春苗、阿晴、紫苏、白露各有固定音色。以后更换录音时请保留文件名和 .meta，修改台词时同步更新字幕与录音。

## 工程检查

- [FarmControls](Assets/Scripts/FarmControls.cs) 管理键位、冲突检测与本机偏好。[Focus](Assets/Scripts/FarmInterface.Focus.cs) 只响应一个现场目标。[BagActions](Assets/Scripts/FarmInterface.BagActions.cs) 用同一份库存管理分组、快捷栏与食用。
- [KitchenOrders](Assets/Scripts/KitchenOrders.cs) 处理菜谱解锁、火候结算和交付。[Interaction](Assets/Scripts/FarmInterface.Interaction.cs) 统一现场交互，[Belt](Assets/Scripts/FarmInterface.Belt.cs) 管理背包顺序和快捷栏，[Trail](Assets/Scripts/FarmInterface.Trail.cs) 管理区域和林地事件。
- 在编辑模式选择 `Tools → Kitchen Story` 下的 `Check inventory and artwork` 和 `Check kitchen orders`，检查物品分组和清洗状态、键位冲突、智能互动条件、区域等级、配方、任务和录音关联。
- [FarmWildlife](Assets/Scripts/FarmWildlife.cs) 在 `HarvestFarm` 运行时放置动物和配套设施。调整位置时，同时检查活动范围、木栏间距和通道。
- [PastureAnimal](Assets/Scripts/PastureAnimal.cs) 控制停留、转向、避让和觅食。[AnimalPose](Assets/Scripts/AnimalPose.cs) 根据步距与地形驱动骨骼，处理落脚、啄食、眨眼和甩尾。
- 退出 Play 模式后，在 Unity 选择 `Tools → Kitchen Story → Check pasture and wildlife`。检查在独立预览场景中模拟 1,800 帧，验证数量、材质、活动边界、动物间距、设施碰撞、野猪避让、追击和返回领地。
