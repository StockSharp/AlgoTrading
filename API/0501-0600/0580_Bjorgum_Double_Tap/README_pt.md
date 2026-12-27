# Bjorgum Double Tap
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia fundos e topos duplos confirmados. Um pivô estrito exige `PivotLength` velas concluídas de cada lado. Só valem trios alternados confirmados fundo–topo–fundo ou topo–fundo–topo; pivôs consecutivos do mesmo tipo preservam o mais extremo.

O pivô central é a linha de pescoço. A borda externa é o menor fundo ou maior topo, e a altura é sua distância ao pescoço. A diferença entre os dois extremos não pode superar `PivotTolerancePercent` por cento da altura. A entrada exige cruzamento estrito do fechamento concluído após confirmar: para cima no fundo e para baixo no topo. Cada padrão entra uma única vez sem posição, com alvo `±Volume`.

Com `direction = +1` para compra e `−1` para venda, fixam-se `stop = edge + direction × height × StopLossFib / 100` e `target = neckline + direction × height × TargetFib / 100`. Retração zero coloca o stop na borda externa. Entradas cujo fechamento já passou alvo ou stop são ignoradas. Um fechamento concluído em qualquer nível encerra todo o saldo real. São níveis fixos por fechamento, não ordens intravela.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `PivotLength` | `50` |
| `PivotTolerancePercent` | `15` |
| `TargetFib` | `100` |
| `StopLossFib` | `0` |
| `CandleType` | `00:01:00` |
