# Dominance Tagcloud — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

明示された同期済み占有率から再現可能な重ならないタグクラウドを生成。面積は割合に比例し、GetBoxとRenderSvgで出力。注文しません。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C#とPythonは同じ計算結果を公開します。確定観測を公表時刻で同期します。このモジュールは報告用データを生成し、売買注文を送りません。

外部系列は指定の意味・単位を持つ別銘柄として明示設定します。欠測は結合シグナルを進めません。BTC/TONの機構テストは実VIX・EPU・占有率・決算履歴を提供しません。

1〜20の異なる銘柄を設定。ゼロ比率は面積ゼロ、配置不能なら全矩形を同率縮小して面積比を維持。GetBoxはコピーを返し、範囲外や合計100超を拒否します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
