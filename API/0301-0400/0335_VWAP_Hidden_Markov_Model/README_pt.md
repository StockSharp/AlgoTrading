# VWAP Hidden Markov Model

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
p=cumulative VWAP((H+L+C)/3,V)
o=(0 if C<C[t-1] else 2)+(1 if V/V[t-1]>1.1 else 0)
T=[[.8,.1,.1],[.2,.7,.1],[.2,.1,.7]]
B=[[.3,.2,.3,.2],[.1,.1,.3,.5],[.5,.3,.1,.1]]
prior=[1/3,1/3,1/3]; posterior[k]=B[k,o]*sum(prior[j]*T[j,k]); normalize
state=argmax(posterior) over last HmmDataLength-1 observations

L_entry: state = 1 AND C > p
S_entry: state = 2 AND C < p
X_L: opposite full target OR native SL
X_S: opposite full target OR native SL
```

Os estados são neutro=0, altista=1 e baixista=2. Matrizes fixas de transição e emissão definem um filtro de probabilidades para frente, reiniciado em cada janela; não há decodificação Viterbi nem treinamento.

VWAP acumula preço típico × volume desde a inicialização, sem reinício diário. Com volume acumulado zero, o valor não está formado.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `HmmDataLength` | `100` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/VwapHiddenMarkovModelStrategy.cs) | [Python](PY/vwap_hidden_markov_model_strategy.py)
