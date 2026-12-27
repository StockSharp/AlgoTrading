# Buy Sell Renko Based
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Constrói blocos Renko com fechamentos base concluídos. O tamanho do intervalo atual é o **ATR de Wilder formado anterior**, sem usar a amplitude futura da vela atual. O primeiro fechamento elegível estabelece a âncora; não opera antes de percorrer um bloco completo.

A continuação exige um bloco desde o último fechamento Renko. Reverter uma direção estabelecida exige dois; os blocos seguintes continuam da reversão. Um movimento grande pode concluir vários blocos, calculados em tempo constante. O tamanho muda entre intervalos base e distâncias incompletas não alteram a direção.

Blocos completos de alta definem `+Volume`, de baixa `−Volume`. A direção oposta negocia toda a diferença para a posição realmente executada. A cor da vela original, sozinha, não permite entrar nem reverter. Não há alvos de lucro nem stops de proteção; o sinal Renko oposto encerra e reverte a exposição.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `AtrLength` | `10` |
| `CandleType` | `00:01:00` |
