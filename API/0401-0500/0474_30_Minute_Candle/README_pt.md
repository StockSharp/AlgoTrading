# Estratégia de Vela de 30 Minutos

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta abordagem compara o preço de abertura da vela atual de 30 minutos com o fechamento da vela anterior.
Se uma nova vela abre acima do fechamento anterior, uma posição comprada é aberta.
Quando já estiver comprado e a próxima vela abrir abaixo do fechamento anterior, a estratégia inverte para uma posição vendida.
Todas as posições abertas são fechadas um minuto antes de a vela atual terminar.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
decision := first_available_minute(new_window)
L := O>previous_complete_window.C && position<=0
S := O<previous_complete_window.C && position>0
required_inputs := {CandleType, 1_minute}
deadline := window.end-CloseBefore
current_market_time>=deadline => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

A regra publicada exige uma posição comprada para abrir venda. Após a liquidação pontual antes do fechamento, um gap de baixa não abre venda a partir de posição zerada.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| CloseBefore | 1 min |

## Código-fonte

- [C#](CS/ThirtyMinuteCandleStrategy.cs)
- [Python](PY/thirty_minute_candle_strategy.py)
