# tb4 — 基于位置的 AR 宠物收集游戏

Unity 2022.3 LTS · C# · GPS + AR · 本地账号系统 · 毕业设计

---

## 项目概述

一款类宝可梦 GO 的移动端 AR 收集游戏，结合**真实 GPS 定位**与**增强现实（AR）**，玩家在现实地图上移动发现事件点，进入 AR 场景完成捕捉、对战、开箱，收集宠物并管理图鉴。

---

## 场景架构

### 场景 1：Menu（主菜单 & 账号系统）

#### 实现功能
- **注册 / 登录**：用户名 + 邮箱 + 密码，注册后自动登录
- **自动登录**：记住上次登录账号，启动时恢复
- **账号隔离**：每个账号独立的 `data_用户名.json` 宠物文件
- **静音开关**：全局 `AudioListener.volume` 切换，支持精灵图切换和颜色变化
- **场景过渡**：全屏淡入淡出动画
- **BGM 音量控制**：主音量和背景音乐独立滑块，PlayerPrefs 持久化

#### 底层逻辑
- **AccountManager**（DontDestroyOnLoad）：`accounts.json` 存储 `{username, email, passwordHash}` 列表。Awake 读取账号表，Start 中自动登录上次账号（延迟到 Start 是为了等 PokemonRepository 就绪）。
- **密码安全**：`SHA256(password)` 存哈希，不存明文。
- **PokemonRepository.SavePath**：已登录时返回 `data_用户名.json`，未登录时兜底 `captured_pets.json`。账号切换时先存旧数据再加载新数据。
- **SceneTransition**：创建全屏黑色 `Image`（sortingOrder=9999），淡出 0.4s → `SceneManager.LoadScene` → 淡入 0.4s。
- **MuteToggle**：`AudioListener.volume` 在 0 和上次音量之间切换，按钮 Image.color 同步变色。

#### 答辩可能提问
> Q: 怎么保证账号数据隔离？
> 每个账号独立 `data_用户名.json`，SavePath 根据 `AccountManager.CurrentAccount` 动态解析。切换时先 flush 旧数据再 load 新数据。

> Q: 密码怎么存的？
> SHA256 哈希，不存明文。`accounts.json` 里只有 hash，登录时比对 hash。

> Q: PokemonRepository 和 AccountManager 的初始化顺序怎么保证？
> AccountManager 的自动登录从 Awake 移到 Start，确保 PokemonRepository.Instance 已创建。

---

### 场景 2：2D GPS Map（地图定位 & 事件生成）

#### 实现功能
- **真实 GPS 定位**：`Input.location` 读取设备经纬度，支持自定义轮询间隔（0=每帧）
- **模拟定位**：WASD 键盘移动 + 触摸拖动平移地图，编辑器测试用
- **ENU 本地坐标系统**：WGS84 球面经纬度投影到平面 East-North 米制坐标
- **Tile 瓦片地图渲染**：3×3 循环瓦片网格，独立 X/Y 缩放适配非正方形地图
- **三种事件点生成**：Capture（捕捉）/ Chest（宝箱）/ Battle（对战），随机分布在玩家周围
- **实时距离标签**：每个 Marker 旁 TMP_Text 显示 ENU 距离
- **事件触发检测**：玩家进入触发半径时触发对应事件
- **地图缩放**：滑条控制，Tile/玩家/Marker 同步缩放
- **即时定位**：无平滑动画，位置直接设置
- **GPS 稳定延迟**：可配首次生成前等待时间（默认 2 秒）
- **刷新定位按钮**：随时重读 GPS 并瞬间跳转到新位置
- **拖动与键盘分离**：模拟模式下拖动和键盘各走各的触发路径

#### 底层逻辑
- **GeoUtils**：核心数学库
  - `LatLonToEastNorth(lat, lon, refLat, refLon)`：经纬度差→ENU 米，经度方向用平均纬度修正 `cos(meanLat)`
  - `EastNorthToLatLon(east, north, refLat, refLon)`：ENU→经纬度反算
  - `LatLonToLogical(lat, lon, refLat, refLon, metersPerLogicalUnit)`：ENU 米→逻辑坐标
  - `LogicalToTileIndices(logicalX, logicalY, logicalHalf, logicalRange)`：把无限坐标折入 3×3 瓦片网格
  - `ComputeMetersPerLogicalUnit(realSideMeters, logicalRange)`：比例因子

- **LocationProvider**：事件驱动 `OnLocationUpdated(lat, lon, alt)`
  - 真实模式：`Input.location.lastData`，变化超过 1e-7°（~1cm）才分发
  - 模拟-键盘：`Input.GetAxisRaw` × `keyboardSpeedMetersPerSec` → `AddSimulateLocationMeters`
  - 模拟-拖动：`OnDragDelta` 事件 → PlayerMapController 转像素为米（负号实现拖拽平移）
  - UI 冲突检测：`EventSystem.IsPointerOverGameObject()` 仅在开始新拖拽时检查

- **PlayerMapController**：坐标转换中枢
  - `OnLocationUpdated`：经纬度 → `LatLonToLogical` → `LogicalToTileIndices` → `LocalLogicalToMapLocalPosition`
  - `LocalLogicalToMapLocalPosition`：`px = localX * pixelsPerLogical`，`pixelsPerLogical = mapHalfSize / logicalHalf`
  - 缩放：`SetMapHalfSize` 改变 `mapHalfSize` → `RecomputeMapping` → `pixelsPerMeterX/Y = pixelsPerLogical / metersPerLogicalUnitX/Y`
  - Tile 同步：缩放后调 `tileManager.UpdateCenterFromLogical` 刷新瓦片布局

- **SpawnManager**：事件生成与显示
  - 三个独立事件类型（Capture/Chest/Battle），各有间隔、触发距离、生成范围、最小距离参数
  - 定时循环：`StartCoroutine` + `WaitForSeconds`
  - 距离标签：`UpdateDistanceLabel` 用 ENU 公式 `√((playerEast-sp.east)² + (playerNorth-sp.north)²)` 算米
  - Marker 定位：`ComputeSpawnMapLocalPosition` 用 `pixelsPerLogical` 与玩家一致的比例因子
  - Marker 坐标转换：用地图容器 `mapRoot.TransformPoint`，不是玩家图标。若 targetParent 在玩家图标下，减玩家位移补偿

- **MapZoomSlider**：比率制缩放
  - `minZoomRatio` / `maxZoomRatio` × 当前 `mapHalfSize` 作为范围
  - `upIsZoomIn` 控制滑条方向

#### 答辩可能提问
> Q: 为什么用 ENU 不用经纬度直接算？
> ENU 是平面直角坐标，spawn 距离直接用 `√(Δx²+Δy²)`。几百米范围内球面误差在毫米级。如果是经纬度要算球面大圆弧长，每次都要反三角，精度没有提升反而更慢。

> Q: 地图缩放怎么保证 Tile、玩家、Marker 同步？
> 三者像素比例都是 `pixelsPerLogical = mapHalfSize / logicalHalf`。缩放改变 `mapHalfSize`，所有绘制同步缩放。

> Q: GPS 精度波动怎么办？
> 消费级 GPS 误差 5-15 米是正常的。加了 `gpsStabilizeDelay` 启动后等一段时间再生成 spawn，避免初始低精度位置。持续移动时每帧读取，1cm 阈值去抖动。

> Q: 没有 GPS 能跑吗？
> 能。`useDeviceLocation = false` 时走模拟模式，键盘 WASD 和触屏拖动都能模拟移动。

---

### 场景 3：AR Scene（捕捉 / 宝箱 / 对战）

#### 实现功能
- **精灵球发射**：手指拖拽蓄力——横向拖拽=偏航角，纵向拖拽=俯仰角，固定发射速度
- **弹道预览**：拖拽时 `LineRenderer` 抛物线预览，含线性阻力衰减
- **球体摄像机绑定**：发射前精灵球挂载在 `Camera.main` 下，手机旋转时保持屏幕位置不变
- **捕捉互动**：球碰撞宠物 → `CatchableCube.OnCaptured` → `CaptureData` 存入仓库
- **宝箱互动**：球碰撞宝箱 → 随机奖励宠物
- **对战模式**：两个生成点——我方从仓库随机抽，敌方从 Resources 随机抽
- **宠物自动旋转**：`PetRotator` 运行时动态挂载，绕 Y 轴持续旋转
- **浮动弹出字**：模板 `TMP_Text` 克隆，上飘+淡出动画，文字颜色在 Inspector 自定义
- **发射/命中音效**：`AudioSource.PlayClipAtPoint` 一次性播放

#### 底层逻辑
- **ARBallCtrl**：球体生命周期管理
  - `InsNewBall()`：从 `Resources/Balls` 加载 prefab → `Instantiate` 在摄像机前方偏下位置 → `SetParent(Camera.main)` 绑定摄像机 → 添加 `Collider`/`Rigidbody`/`ARShootBall` 组件
  - Instance 冲突处理：新场景的组件只销毁旧组件（`Destroy(old)`），不销毁所在 GameObject（避免误杀 PokemonRepository）

- **ARShootBall**：发射与控制
  - 拖拽中：球跟随手指在摄像机前方深度处移动
  - `ComputeLaunchVelocity(dragDelta)`：`dx` → 绕 Y 轴偏航角（`yawDeg = dx * sensitivity`，截断 ±60°）；`dy` → 绕摄像机右轴俯仰角（`pitchDeg = dy * sensitivity`，截断 ±70°）；水平速度 `launchSpeed`，垂直速度 `launchSpeed * tan(pitchRad)`
  - 预览：`DrawPredictedTrajectory` 含 `v *= (1 - drag*dt)` 衰减
  - 碰撞：检测 `IARHitTarget`（敌人）和 `CatchableCube`（捕捉）

- **PetSpawner / ChestSpawner / BattleSpawner**：
  - 各含独立 Popup 模板和文字配置，`StartCoroutine(ShowPopup())` 克隆一份→设置文字→上飘+淡出→销毁
  - BattleSpawner 的特殊逻辑：两个生成点，两段不同的 popup 文字

- **ARTriggerManager**：按钮绑定
  - 用 `GameObject.Find(buttonName)` 按名称查找按钮，代码绑 `onClick.AddListener`
  - 不使用 Inspector 序列化引用（防止场景跳转后 Missing）

#### 答辩可能提问
> Q: 球怎么跟随手指又保持 3D 位置？
> 拖拽时球作为 Camera 子节点，位置在 `Camera.ScreenPointToRay(dragPos).GetPoint(depthDistance)` 的世界坐标转 local 坐标。发射时 `transform.parent = null` 脱离。

> Q: 弹道预览和实际轨迹一致吗？
> 预览做了线性阻力近似：`vel *= (1-drag*dt)^step`。`linearDrag = 0.3` 时衰减量与 Rigidbody 实际减速基本吻合。

> Q: AR 模式用的是 ARFoundation 吗？
> 目前是纯 3D 场景实现，模型在固定点位生成。未来可接入 ARCore/ARKit 做真实相机穿越。

---

### 场景 4：Sprite Cache（背包/图鉴）

#### 实现功能
- **网格卡片展示**：`GridLayoutGroup` 动态创建 `SlotUI` 卡片
- **6 模式下拉排序**：时间↓/时间↑/战力↓/战力↑/名称 A-Z/名称 Z-A
- **实时刷新**：`OnChanged` 事件自动更新 UI
- **宠物详情**：点击卡片弹出属性面板（战力/性格/年龄/性别/捕获时间）
- **3D 模型预览**：`ModelPreviewController` 可旋转缩放
- **空状态处理**：仓库为空时优雅显示

#### 底层逻辑
- **InventoryUI**：`Awake` 创建 `maxSlots` 个 slot，`Refresh()` 排序后填充。`TMP_Dropdown` 选排序方式，回调里重新排序+刷新。
- **SlotUI**：显示宠物精灵图（`Resources.Load<Sprite>` by prefabName）、名称、战力。
- **PokemonRepository**：`List<CaptureData>` ↔ JSON `JsonUtility`，`OnChanged` 事件驱动 UI。
- **ModelPreviewController**：加载 pet prefab 到预览场景，触屏旋转+缩放，自动光照设置。

#### 答辩可能提问
> Q: 排序性能怎么样？
> 用 `List<T>.Sort(Comparison<T>)`，O(n log n)。背包上限 20 个，性能无压力。

> Q: 抓到的宠物数据存在哪？
> `Application.persistentDataPath`，JSON 格式。已登录账号对应 `data_用户名.json`，未登录兜底 `captured_pets.json`。

---

## 跨场景技术要点

### 场景过渡
`SceneTransition`（DontDestroyOnLoad）自动创建全屏遮罩 `Image`，`LoadScene()` → 淡出→加载→淡入。所有跳转按钮调用 `SceneTransition.LoadScene()`。

### 音频
- `BGMPlayerController`：持久化背景音乐
- `MuteToggle`：全局静音按钮 + Image 颜色/Sprite 状态指示
- `AudioSource.PlayClipAtPoint`：发射/命中音效，临时音源自动清理

### 数据存储路径
```
Application.persistentDataPath/
  ├─ accounts.json           ← 账号表
  ├─ data_alice.json         ← Alice 的宠物
  └─ data_bob.json           ← Bob 的宠物
```
PlayerPrefs：静音状态、音量值。

---

## 构建与部署

1. Build Settings 中 Menu 场景置顶（Scene 0）
2. 宠物预制体放 `Assets/Resources/Pets/`
3. 精灵球预制体放 `Assets/Resources/Balls/`
4. `LocationProvider` 的 `initialLat`/`initialLon` 设为地图覆盖区域的真实中心经纬度
5. `realMapWidthMeters`/`realMapHeightMeters` 设为地图实际覆盖范围（米）
6. 平台：Android（IL2CPP, ARM64）
