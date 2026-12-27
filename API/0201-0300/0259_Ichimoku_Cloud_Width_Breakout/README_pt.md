# Ichimoku Cloud Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Quando a nuvem de Ichimoku fica excepcionalmente larga, um fechamento acima dela abre uma compra e um fechamento abaixo abre uma venda. Dentro da nuvem não há entrada.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = AvgPeriod
k = Multiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > max(A,B)
S: x > B+ ∧ C < min(A,B)
X_L: x ≤ μ
X_S: x ≤ μ
```

n e k são os parâmetros de janela e multiplicador abaixo.

A e B são os valores Senkou deslocados do indicador Ichimoku do StockSharp. Não há entrada com o preço dentro da nuvem.

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

O stop fica a `StopLoss`% e a realização de lucro a 2%. A proteção local usa o preço real de entrada, monitora as ofertas de compra e venda e encerra toda a posição a mercado. O preço de execução pode diferir do gatilho.

## Parâmetros padrão

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopLoss = 2.0
```

## Código-fonte

[C#](CS/IchimokuWidthBreakoutStrategy.cs) | [Python](PY/ichimoku_width_breakout_strategy.py)
