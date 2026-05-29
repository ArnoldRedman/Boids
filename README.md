# Boids 鱼群模拟

基于 Unity 的 Boids 鱼群算法实现，使用圆锥体（Cone）作为鱼的模型，模拟鱼群的群体行为。

## 算法概述

Boids 算法由 Craig Reynolds 于 1986 年提出，通过三条简单规则模拟群体行为：

1. **对齐（Alignment）**：每条鱼朝向邻居的平均速度方向转向
2. **凝聚（Cohesion）**：每条鱼朝向邻居的质心移动
3. **分离（Separation）**：每条鱼与过近的邻居保持距离

仅靠这三条规则，鱼群就能涌现出自然的群体运动效果。

## 实现思路

### 整体架构

- `BoidManager`：管理鱼群生成、全局参数配置、边界可视化
- `Boid`：单体鱼的行为逻辑，包含避障、Boids 规则、边界力计算

### 避障算法

鱼沿速度方向（鱼头方向）向前发射射线，检测 `Obstacle` 层的障碍物：

1. 前方无障碍 → 正常执行 Boids 规则
2. 前方有障碍 → 依次增大偏移角度（15°、30°、45°...），在每层角度上均匀分布 6 条射线，扫描 360° 方向
3. 找到第一条不与障碍物相交的射线 → 计算转向力，沿该方向避障
4. 所有方向都有障碍 → 原地掉头

**关键设计**：避障时暂停 Boids 规则，避免避障力与群体力互相抵消导致鱼撞墙。

### 软边界系统

使用软边界力替代硬传送，防止鱼飞出活动范围：

- **蓝色框**：外边界（`boundsSize`），鱼群活动的最大范围
- **黄色框**：内安全区（`boundsSize - boundsMargin`），鱼在此区域内自由游动
- 鱼进入缓冲区后受到反向推力，越靠近外边界力越大

### 邻居缓存优化

每条鱼每帧只需计算一次邻居列表，对齐、凝聚、分离三个规则共享同一份邻居数据，避免重复遍历。

### 朝向计算

圆锥体 Y 轴为鱼头方向，使用 `Quaternion.LookRotation` + 90° 偏移将 Y 轴对齐速度方向，并通过 `Slerp` 平滑过渡。

## 场景结构

```
SampleScene
├── Main Camera          # 主摄像机
├── Directional Light    # 平行光
├── Global Volume        # 后处理
├── BoidManager          # 鱼群管理器（挂载 BoidManager 脚本）
├── Obstacle1            # 障碍墙（Obstacle 层）
├── Obstacle1 (1)        # 障碍墙
├── Obstacle1 (2)        # 障碍墙
├── Obstacle1 (3)        # 障碍墙
├── Ground               # 地面（Obstacle 层）
└── Ground (1)           # 天花板（Obstacle 层）
```

## 可调参数

### 生成设置
| 参数 | 默认值 | 说明 |
|------|--------|------|
| boidCount | 50 | 鱼的数量 |
| boundsSize | (30, 20, 30) | 活动范围半尺寸 |

### 速度设置
| 参数 | 默认值 | 说明 |
|------|--------|------|
| minSpeed | 3 | 最小速度 |
| maxSpeed | 8 | 最大速度 |
| rotationSpeed | 5 | 转向平滑度 |

### 避障设置
| 参数 | 默认值 | 说明 |
|------|--------|------|
| obstacleDetectionDistance | 5 | 射线检测距离 |
| obstacleAngleStep | 15 | 角度步进 |
| obstacleMaxAngle | 90 | 最大偏移角度 |
| raysPerRing | 6 | 每层射线数 |
| obstacleAvoidanceStrength | 30 | 避障力强度 |
| obstacleLayer | Layer 6 | 障碍物层级 |

### Boids 规则
| 参数 | 默认值 | 说明 |
|------|--------|------|
| perceptionRadius | 8 | 感知半径 |
| separationDistance | 3 | 分离距离 |
| alignmentWeight / Strength | 1 / 2 | 对齐权重 / 力度 |
| cohesionWeight / Strength | 1 / 1 | 凝聚权重 / 力度 |
| separationWeight / Strength | 1.5 / 3 | 分离权重 / 力度 |

### 边界设置
| 参数 | 默认值 | 说明 |
|------|--------|------|
| boundsMargin | 5 | 安全区宽度 |
| boundsForce | 10 | 边界力强度 |

## 运行方式

1. 用 Unity 打开本项目
2. 打开 `Assets/Scenes/SampleScene`
3. 点击 Play 运行
4. 选中 BoidManager 对象可在 Scene 视图看到蓝色/黄色边界框
5. 在 Inspector 中调整参数实时观察效果
