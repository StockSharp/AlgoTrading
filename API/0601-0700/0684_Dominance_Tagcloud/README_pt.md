# Dominance Tagcloud — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Percentuais explícitos sincronizados criam nuvem reproduzível sem sobreposição. Áreas proporcionais, geometria GetBox e SVG rotulado; sem ordens.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
0<=dominance_i<=100; sum(dominance_i)<=100
width_i = CanvasWidth*sqrt(FillRatio*dominance_i/100)*scale
height_i = CanvasHeight*sqrt(FillRatio*dominance_i/100)*scale
scale = 1,0.8,0.64,...; placement RNG seed = Seed
snapshot = exact same finished OpenTime for all Securities
GetBox -> [x,y,width,height]; RenderSvg -> standalone labeled SVG
```

C# e Python publicam os mesmos resultados. Observações concluídas são sincronizadas pelo horário de publicação. O módulo informa dados sem enviar ordens.

Séries externas são fornecidas explicitamente como instrumentos distintos com significado e unidades indicados. Ausências não avançam o sinal conjunto. BTC/TON não fornecem histórico real de VIX, EPU, dominância ou resultados.

Configure 1–20 instrumentos únicos. Participação zero tem área zero; falta de espaço reduz igualmente todas as caixas. GetBox retorna cópia; percentuais inválidos ou soma >100 são recusados.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `Securities` | `[]` |
| `Seed` | `17` |
| `CanvasWidth` | `1000` |
| `CanvasHeight` | `600` |
| `FillRatio` | `0.65` |
