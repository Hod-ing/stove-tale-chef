# stove-tale-chef
基于 Unity 的 3D 角色扮演 + 经营模拟游戏《灶台物语 —— 从厨房小白到大厨》。玩家在田园、湖畔、森林采集食材，回厨房按食谱烹饪，完成村民订单，积累经验成长为大厨。含低多边形自制模型、PBR 材质、自定义 Shader、Lightmap 烘焙、Mecanim 动画、多场景切换及背包 / 烹饪 / 订单 / 成长 / 商店 / 存档系统。
项目简介：一句话玩法循环（采集→烹饪→交付→成长→采购）
技术栈：Unity、C#、Mecanim、UGUI、ScriptableObject、PBR、自定义 Shader、Lightmap
系统清单：背包、采集交互、烹饪、订单任务、等级成长、经济商店、存档、场景切换
场景：田园（新手）、湖畔（垂钓）、森林（狩猎）、室内厨房
角色：新手厨师、村民 / NPC
组员：陈宣邑 1240280044、娄钰鑫 1240280047

## 场景与模型

用 Unity `2022.3.62f3c1` 打开仓库根目录。当前构建入口是 [HarvestFarm](Assets/Scenes/HarvestFarm.unity)。[FarmKitchen](Assets/Scenes/FarmKitchen.unity) 和 [ForestValley](Assets/Scenes/ForestValley.unity) 是编辑器合并室内、森林和替换厨房物件时使用的源场景。两者保留在工程中，无需加入构建列表。

| 目录 | 用途 |
| --- | --- |
| [Models/Animals](Assets/Models/Animals) | 五种动物的高精度源文件、原始动画和贴图。小猪的 `PigLocomotion.controller` 保留作素材参考。 |
| [Resources/Pasture](Assets/Resources/Pasture) | 农场运行时使用的轻量骨骼模型、眼睛与毛色材质、鸡舍、草料架、木栏和撒粮地。 |
| [Models/Characters](Assets/Models/Characters) | 萝卜婶、铜扣、阿鲤的源模型和贴图，以及绿裙、黄裙两个备用角色。村民运行时材质仍引用此处的贴图。 |
| [Resources/Villagers](Assets/Resources/Villagers) | 游戏按角色加载的轻量版村民模型、材质和着色器。萝卜婶对应 `Aunt`，铜扣对应 `Merchant`，阿鲤对应 `Fisher`。 |
| [Models/KitchenItems](Assets/Models/KitchenItems) | 64 个物件模型，包含现有钓竿。编辑器工具按此目录和文件名加载。 |
| [Models/Fishing](Assets/Models/Fishing) | 单独保留的高精度鱼竿和配套贴图，供后续精简或替换。 |

模型和贴图移动时一并保留对应的 `.meta`。每个模型保留一套源文件，金属度、粗糙度和打包的材质参数贴图使用线性颜色空间。备用高精度模型放在 `Resources` 外，接入场景前先检查面数和材质。

[剧情与玩法补充](灶台物语-剧情与玩法补充.md) 记录剧情和玩法设计。已接入的烹饪流程见[灶台与交付试玩指南](灶台与交付试玩指南.md)。

## 牧场和林缘

从厨房门前出发，绕过水井到南瓜地外侧，可以看到鸡舍和三只鸡。往西走，菜园南边有两只羊，湖边小屋南侧的草地有一头牛。沿石板路向南走到路尽头，西侧有小猪，东南侧林缘有野猪。

靠近时动物会抬头看人。站着不动，牛羊和鸡会逐渐恢复觅食。继续靠近野猪，它会避开玩家。靠近鸡、牛、羊或小猪按 **E** 喂食。鸡蛋和牛奶可放进背包，直接下锅做三道新菜。旧存档可继续使用，原来的两份订单不变。详见[牧场试玩步骤](灶台与交付试玩指南.md#从牧场到餐桌)。

- [FarmWildlife](Assets/Scripts/FarmWildlife.cs) 在 `HarvestFarm` 运行时放置动物和配套设施。调整位置时，同时检查活动范围、木栏间距和通道。
- [PastureAnimal](Assets/Scripts/PastureAnimal.cs) 控制停留、转向、避让和觅食。[AnimalPose](Assets/Scripts/AnimalPose.cs) 根据步距与地形驱动骨骼，处理落脚、啄食、眨眼和甩尾。
- 退出 Play 模式后，在 Unity 选择 `Tools → Kitchen Story → Check pasture and wildlife`。检查在独立预览场景中模拟 1,800 帧，验证数量、材质、活动边界、动物间距、设施碰撞和野猪避让。
