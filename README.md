# Vetra

Plugin para **Revit 2027** que gera **famílias paramétricas reais** de portas, janelas, claraboias e componentes de parede cortina.

Cada família gerada é um `.rfa` nativo, criado a partir do template oficial da categoria, com:

- **Planos de referência** cotados e rotulados com parâmetros e fórmulas.
- **Geometria travada** nos planos (alinhamentos com cadeado), que flexiona quando os parâmetros mudam.
- **Parâmetros de tipo e de instância**: dimensões, construção, materiais, visibilidade e dados técnicos (fogo, acústica, transmitância).
- **Tipos múltiplos**, com tabela editável e importação/exportação em CSV.
- **Símbolos 2D**: giro da folha em planta e sentido de abertura em elevação.
- **Recorte do hospedeiro**: abertura do template ou vazio com a forma da peça.
- **Especificação gravada dentro da família**, para reabrir, editar e regenerar.

## Catálogo

**130 famílias**, cobrindo 100% dos itens de [`docs/catalogo.md`](docs/catalogo.md). O índice completo está em [`docs/receitas.md`](docs/receitas.md).

| Grupo | Famílias | Exemplos |
|---|---|---|
| Portas | 45 | giro 1–4 folhas, vaivém, pivotante, correr (no vão, aparente, embutida), sanfonada, balcão, vidro temperado, garagem (enrolar, seccional, basculante), giratória 2/3/4 alas, automática, elevador, blindada, cofre, portões, técnica |
| Janelas | 47 | fixa, panorâmica, vitrine, corta-fogo, correr 2/3/4, guilhotina, giro, maxim-ar, basculante, vitrô, pivotante, oscilo-batente, venezianas, canto, piso a teto, arco pleno, arco abatido, redonda, oval, trapezoidal, triangular, ogiva, meia-lua, sextavada, segurança |
| Claraboias | 28 | fixa, estrutural, basculantes (3 eixos), pivotante, projetante, deslizante, modular, linear, lanternas (linear, retangular, arco, pirâmide, exaustão), domos (circular, elíptico, poligonal), piramidais, shed, tubular, de piso, com persiana/brise, fachada inclinada |
| Parede cortina | 10 | painéis de vidro, cego, com divisões e veneziana; janelas maxim-ar, correr, giro e fixa; portas 1 e 2 folhas |

Variações como lado, sentido de abertura, bandeira, visor, veneziana, almofadas, divisões de vidro, grade, tela, peitoril, guarnição, soleira, barra antipânico, mola aérea, motor e sensor são **parâmetros da família**, não arquivos separados.

## Estrutura

```
src/Vetra.Core      núcleo independente do Revit: fórmulas, receitas, catálogo, validação, especificação (JSON/CSV)
src/Vetra.Revit     add-in: motor de geração de famílias, interface WPF, comandos e faixa de opções
tests/              testes do núcleo (rodam sem Revit)
tools/GerarDoc      gera docs/receitas.md e os exemplos de especificação
deploy/             manifesto .addin e scripts de instalação
docs/               catálogo, ferramentas, receitas e exemplos
```

Ver [`docs/plugin-ferramentas.md`](docs/plugin-ferramentas.md) para a arquitetura e as funções.

## Compilar e instalar (Windows)

Requisitos: Revit 2027 e o SDK do .NET 10. As referências da API do Revit vêm do pacote NuGet `Nice3point.Revit.Api` 2027, então não é preciso apontar para a pasta do Revit.

```powershell
dotnet build src/Vetra.Revit -c Release
```

```powershell
powershell -ExecutionPolicy Bypass -File deploy/Instalar.ps1
```

O script copia `Vetra.Revit.dll` e `Vetra.Core.dll` para `%AppData%\Autodesk\Revit\Addins\2027\Vetra\` e instala o `Vetra.addin`. Ao abrir o Revit, aparece a aba **Vetra**.

Para rodar os testes do núcleo (Windows, macOS ou Linux):

```bash
dotnet test tests/Vetra.Core.Tests
```

## Uso

1. **Vetra › Gerar › Porta / Janela / Claraboia / Parede cortina** abre o gerador filtrado. **Biblioteca** abre todos os modelos.
2. Escolha o modelo, ajuste os parâmetros e a tabela de tipos (ou importe um CSV).
3. **Validar** confere fórmulas, cotas e perfis em todos os tipos, antes de abrir o Revit.
4. **Gerar família** cria o `.rfa`, testa a flexão de todos os tipos, salva e, se marcado, carrega no projeto.
5. Para alterar depois: selecione a peça no projeto e use **Editar família**. A especificação gravada na família é reaberta e a família é regenerada no lugar.

Outros comandos:

- **Gerar catálogo**: gera as 130 famílias de uma vez.
- **De arquivo JSON**: gera a partir de especificações (exemplos em [`docs/exemplos`](docs/exemplos)).
- **Validar família**: testa os tipos de uma família carregada.
- **Relatório de tipos**: gera um CSV com todos os tipos Vetra do projeto.
- **Configurar**: define as pastas de templates e de saída, e templates específicos por modelo.

## Como a família fica paramétrica

O núcleo descreve cada família como uma **receita**: parâmetros, planos e formas.

- Cada **plano** fica a uma distância de outro plano (ou da origem), e essa distância é uma fórmula. No Revit, vira uma cota entre os dois planos rotulada com um parâmetro de fórmula (`Cota_###`).
- Cada **forma** é uma extrusão, revolução ou mistura cujo perfil é definido por vértices na interseção de planos.
- No Revit, o motor trava as faces nos planos (alinhamento com cadeado), trava as arestas de vértices inclinados e rotula os raios dos arcos.
- Visibilidade, material e subcategoria são associados a parâmetros da família.
- **Quantidades variáveis** (folhas da sanfonada, divisões de vidro, lâminas, barras, seções, módulos, dentes de shed) usam peças repetidas até um máximo, controladas por parâmetros sim/não com fórmula.

Antes de chegar ao Revit, o validador do núcleo avalia todas as fórmulas em todos os tipos e confere:

- sintaxe aceita pelo Revit (sem decimais, só funções nativas);
- coerência de unidades;
- cotas sempre positivas e do mesmo lado;
- perfis fechados, sem autointerseção e sem inversão.

## Estado da verificação

| Item | Situação |
|---|---|
| Núcleo (fórmulas, 130 receitas, validação, JSON/CSV) | 283 testes automatizados passando |
| Cobertura do `docs/catalogo.md` (seções 1 a 3) | 100%, verificada por teste |
| Add-in contra a API do Revit 2027 | compila sem erros e sem avisos (`net10.0-windows`) |
| Execução dentro do Revit | **ainda não testada** (o ambiente de desenvolvimento não tem Revit) |

O motor foi escrito para não perder a família quando algo falha:

- cada plano, forma e símbolo é criado em sua própria transação;
- se o travamento de uma forma falhar, ela é recriada sem travamento e o relatório registra o caso;
- ao final, cada tipo é testado (flexão) e os tipos que falham aparecem no relatório.

Pontos a conferir no primeiro teste no Revit 2027:

1. **Templates em português**: a busca automática procura os nomes em inglês e português. Se não encontrar, indique a pasta ou o arquivo em **Configurar**.
2. **Origem das janelas**: o motor usa a base da abertura do template como peitoril.
3. **Claraboias**: usam o template baseado em face e tentam a categoria Janelas. Se o Revit não aceitar, ficam como Modelo genérico (registrado no relatório).
4. **Formas com arcos e inclinações** (janelas especiais, domos, pirâmides, shed): o travamento de arestas e as cotas de raio são feitos por melhor esforço. Verifique no relatório quais formas ficaram sem travamento.
5. **Recortes com vazio** (formas especiais, porta embutida, claraboias): o motor liga o vazio ao hospedeiro. Se não conseguir, mantém a abertura retangular do template e avisa.
6. **Desempenho**: famílias grandes (porta de 4 folhas, janelas com muitas divisões) têm 100 a 250 planos e podem levar de dezenas de segundos a alguns minutos para gerar.

Ao testar, envie o relatório exibido ao final da geração (também salvo como `.txt` na pasta de saída). Ele lista exatamente o que precisa de ajuste.

## Adicionar um modelo

1. Crie uma receita em `src/Vetra.Core/Catalogo/` usando `ReceitaBuilder` e as peças de `Pecas.cs`.
2. Rode `dotnet test`: o validador confere a receita em todos os tipos.
3. Rode `dotnet run --project tools/GerarDoc` para atualizar `docs/receitas.md`.
