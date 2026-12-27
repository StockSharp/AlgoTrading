# EMA 10 55 200 Long Only MTF — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Apenas long com cruzamentos EMA10/55/200/500 e confirmação diária/semanal concluída; cruzamento contrário ou stop de 5% encerra.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
long = flat && dailyEMA55>dailyEMA200 && weeklyEMA55>weeklyEMA200
    && ((crossUp(EMA10,EMA55) && H>EMA55) || crossUp(EMA55,EMA200) || crossUp(EMA10,EMA500))
exit = crossDown(EMA10,EMA200) || crossDown(EMA10,EMA500) || C<=A*(1-StopLossPercent/100)
higher frames: completed observations only
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

Padrões publicados são preservados. O mês incluído de 2024 não cobre 2025 nem aquecimento de 12×30 dias ou 200 semanas. Testes verificam esses limites e declaram perfis mecânicos menores ou com datas deslocadas.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `4 h` |
| `EmaLength1` | `10` |
| `EmaLength2` | `55` |
| `EmaLength3` | `200` |
| `EmaLength4` | `500` |
| `DailyCandleType` | `1 d` |
| `WeeklyCandleType` | `7 d` |
| `StopLossPercent` | `5` |
