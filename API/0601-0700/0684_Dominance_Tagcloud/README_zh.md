# Dominance Tagcloud — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

显式同步的占比数据生成可复现、无重叠的标签云。矩形面积与占比成比例；GetBox返回几何，RenderSvg输出带标签SVG，不下单。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C#与Python输出相同计算结果。完成的观察按发布时间同步。该模块生成报告数据，不发送交易订单。

外部序列必须显式配置为不同证券，使用规定的含义与单位；缺失值不推进联合信号。BTC/TON机制测试不是真实VIX、EPU、占比或财报历史。

配置1–20个不同占比证券。零份额面积为零；若放置失败，所有框统一缩小保持面积比。GetBox返回副本，越界份额或总和超过100会拒绝。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
