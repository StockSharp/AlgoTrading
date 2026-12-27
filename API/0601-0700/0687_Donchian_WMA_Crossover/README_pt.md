# Donchian WMA Crossover — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Apenas long em 2025: limite inferior Donchian cruza WMA; saída com lucro de 0,01%, cruzamento contrário com WMA caindo ou mudança de ano.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
D = min(L,DonchianLength); W = WMA(C,WmaLength)
long = year(OpenTime)==TradingYear && crossUp(D,W)
exit = C>=A*(1+TakeProfitPercent/100)
    || (crossDown(D,W) && W<prior(W)) || year(OpenTime)!=TradingYear
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

Padrões publicados são preservados. O mês incluído de 2024 não cobre 2025 nem aquecimento de 12×30 dias ou 200 semanas. Testes verificam esses limites e declaram perfis mecânicos menores ou com datas deslocadas.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 min` |
| `DonchianLength` | `7` |
| `WmaLength` | `62` |
| `TakeProfitPercent` | `0.01` |
| `TradingYear` | `2025` |
