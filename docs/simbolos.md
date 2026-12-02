# Como ler os símbolos de abertura

Os símbolos aparecem em **vermelho tracejado** na elevação e na planta das famílias Vetra. A elevação é vista **do lado para onde a folha abre** (o lado interno, nas portas e janelas comuns).

## Regra única

> **As linhas se encontram no lado das dobradiças (ou do eixo).**
> O lado aberto do "V" é o lado que se afasta quando a folha abre.

## Elevação

| Desenho | Abertura | Onde ficam as dobradiças/eixo |
|---|---|---|
| "V" deitado com a ponta à **esquerda** (`<`) | Giro (porta ou janela de abrir) | à esquerda |
| "V" deitado com a ponta à **direita** (`>`) | Giro | à direita |
| "V" de cabeça para baixo, ponta **em cima** (`Λ`) | Maxim-ar (projetante) | em cima: a folha abre empurrando a parte de baixo para fora |
| "V" com a ponta **embaixo** | Basculante (tombar) | embaixo: a parte de cima tomba para dentro |
| `<` grande + **"V" pequeno no centro da base** | Oscilo-batente | giro pelas dobradiças laterais **e** tombar pelo eixo inferior |
| Linha cheia no meio + "V" | Pivotante | no eixo da linha (pivô) |
| **Seta** horizontal | Correr | a seta aponta para onde a folha corre ao abrir |
| **Seta** vertical | Guilhotina | a seta aponta para onde o caixilho sobe |

Antes da versão 1.4 o oscilo-batente era desenhado com dois "V" grandes sobrepostos, formando um "X" difícil de entender. Agora o tombar é um "V" pequeno junto à base.

## Planta

- **Arco + linha da folha**: giro de 90°. A linha sai da dobradiça; o arco mostra o caminho da borda da folha.
- **Dois arcos opostos**: vaivém ou pivotante (abre para os dois lados).
- **Folha aberta desenhada**: quando o parâmetro de instância **Abertura** é maior que 3°, a planta mostra a folha girada no ângulo pedido em vez do arco.

## Lado e sentido no projeto

O lado das dobradiças e o lado para onde a porta abre são escolhidos **no projeto**, com as setas de inversão do Revit (as setas azuis ao selecionar a porta) ou com a barra de espaço. O símbolo acompanha a inversão.

## Abertura em graus

Portas de giro, janelas de abrir e portas de giro do criador têm o parâmetro de instância **Abertura**:

- `0°`: folha fechada, com todo o detalhamento (almofadas, vidros, ferragens);
- de `3°` a `90°`: folha aberta no ângulo pedido (placa com a espessura da folha), visível em 3D e no corte da planta.

Cada porta do projeto pode ter o seu ângulo: por exemplo, 90° nas portas de uma planta de layout e 0° nas elevações.
