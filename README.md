# Vetra

Plugin para **Revit 2027** que gera **famílias paramétricas reais** de portas, janelas, claraboias, componentes de parede cortina e vãos.

Cada família gerada é um `.rfa` nativo, criado a partir do template oficial da categoria, com:

- **Planos de referência** cotados e rotulados com parâmetros e fórmulas.
- **Geometria travada** nos planos (alinhamentos com cadeado), que flexiona quando os parâmetros mudam.
- **Parâmetros de tipo e de instância**: dimensões, construção, materiais, visibilidade e dados técnicos (fogo, acústica, transmitância).
- **Tipos múltiplos**, com tabela editável e importação/exportação em CSV.
- **Símbolos 2D**: giro da folha em planta e sentido de abertura em elevação.
- **Recorte do hospedeiro**: abertura do template ou vazio com a forma da peça.
- **Especificação gravada dentro da família**, para reabrir, editar e regenerar.
- **Dados BIM**: OmniClass, UNIFORMAT II (também no código de montagem do Revit), campo NBR 15965, fabricante, modelo e URL, gravados como **parâmetros compartilhados** com GUID estável, prontos para tabelas e etiquetas.

## Catálogo

**345 famílias** na versão 1.5, para todo tipo de imóvel (residencial, comercial e varejo, corporativo, industrial e logística, saúde, educacional, hotelaria, institucional, segurança e estilos históricos), cobrindo 100% dos itens de [`docs/catalogo.md`](docs/catalogo.md). Veja a **[galeria com a miniatura de cada família](docs/galeria.md)** e o índice detalhado em [`docs/receitas.md`](docs/receitas.md).

| Grupo | Famílias | Exemplos |
|---|---|---|
| Portas | 136 | giro 1–4 folhas, vaivém, pivotante, correr (no vão, aparente, embutida, empilhável, elevar e correr), camarão 2, 4 e 6 folhas, sanfonada, holandesa, com painel lateral, celeiro, balcão, vidro temperado, garagem, giratória 2/3/4 alas e detectora de metais, automática, elevador, corta-fogo (de giro e de correr), acústica, blindada, cofre, técnica, alçapão; **portões** (correr 1 e 2 folhas, autoportante, giro, pivotante automático, articulado, basculante, enrolar, industrial com postigo, cancela) e **fachadas de muro** (pilares, chapéu, cobertura, caixa de correio, interfone, conjunto garagem + social); entrada pivotante, com grade, storefront, serviço; enrolar transvision, tiras de PVC, porta rápida, guilhotina industrial, doca; hospitalar de leito, hermética, radiológica, frigorífica, sala limpa, sala de aula, **acessível NBR 9050**; cela, vidro blindado, hotel, comunicação entre quartos, vaivém inox; colonial, shoji, fusuma, ferro forjado, art déco; **portões de design** (brise, vidro, lanças, arqueado, madeira, porteira, chapa perfurada, misto, ripas horizontais, alambrado, suspenso, telescópico, pivô central) e 21 portas montadas no criador (inclui minimalista preta, industrial com pinázios, pivotante ripada, vidro canelado) |
| Janelas | 97 | fixa, panorâmica, vitrine, corta-fogo, correr 2/3/4/6, guilhotina, giro, maxim-ar (1, 2, 3 e sobreposta), basculante, fixa com basculante, vitrô, pivotante, oscilo-batente, venezianas, dobrável, canto, piso a teto, bay window 30°/45°/90°, bow window, arco pleno, arco abatido, redonda, rosácea, oval, trapezoidal, triangular, ogiva, lanceta, sobrancelha, meia-lua, sextavada, palladiana, clerestório, emergência, integrada com persiana, envidraçamento de sacada, segurança; fita contínua, basculante industrial, veneziana industrial, guichê blindado com passa-documentos, sala de aula, limitador de abertura, persiana entre vidros, acústica, cela, colonial de guilhotina e de giro, treliça (rótula); 21 janelas montadas no criador (tripartida, fita, leque, mosaico, treliça, gradeada, correr de 4 folhas, colonial, minimalista de perfil fino, industrial, brise lateral, panorâmica...) |
| Claraboias | 36 | fixa, estrutural, basculantes (3 eixos), pivotante, projetante, deslizante, janela de telhado, modular, linear, lanternas, coberturas de átrio (2 e 4 águas), monitor de galpão, domos (circular, elíptico, poligonal, base quadrada), piramidais, shed, tubular, de piso, escotilha, exaustor de fumaça (SHEV), com persiana/brise, fachada inclinada, abóbada zenital contínua |
| Parede cortina | 30 | painéis de vidro, cego, spandrel, shadow box, com divisões, veneziana, com brise, structural glazing, pele de vidro com tampas, fotovoltaico (BIPV) e muxarabi; janelas maxim-ar, correr, giro, fixa, basculante e oscilo-batente; portas 1 e 2 folhas, de correr, pivotante e automática; divisórias ripadas e de vidro canelado, mosaico, treliça, janela projetante, porta com bandeira e de correr para cortina |
| Vãos | 20 | **vãos de parede cortina** (desenhados com a ferramenta Parede, recortam a alvenaria): recorte puro com **formato pelo perfil** (arco pleno, abatido, ogival, três centros, meia-lua, óculo, topo inclinado, empena, trapézio, losango, hexágono, octógono, cantos arredondados — comando Formato do vão), passagem com guarnição e soleira, janela com peitoril e pingadeira, derrame, nicho com prateleiras, passa-prato com bancada, cobogó, brise vertical, grade fixa, veneziana de ventilação e vidro fixo sem caixilho; passagens de duto e de tubulação; vãos retangular e circular em laje/forro/telhado; ar-condicionado; portinhola de inspeção; caixa de correspondência; nicho de medidores; portinhola pet; **shaft multipavimento** (comando) |
| Guarda-corpos | 26 | vidro com perfil U, spigots, fixação lateral, montantes de inox, pinças em montantes redondos, corrimão de madeira, escada e curvo; barras verticais (reto e escada), tubos horizontais, cabos de aço horizontais e verticais, tela, chapa perfurada, chapa expandida, policarbonato, PVC, ripado vertical e horizontal, balaústres torneados, ferro forjado, mureta com gradil, alvenaria com rufo, concreto aparente e corrimão duplo de parede |

Variações como lado, sentido de abertura, bandeira, tipo de folha (lisa, visor, veneziada, vidro, almofadada, palheta, lambril, ripada, meio vidro), divisões de vidro, grade, tela, peitoril, guarnição, soleira, verga e contraverga, guarda-corpo, barra antipânico, mola aérea, motor e sensor são **parâmetros da família**, não arquivos separados. Na v1.2 entram também preenchimento de portão (barras, chapa cega, lambril, gradil, ripado), postigo, pilares de muro, chapa de proteção contra impacto e bate-maca.

### Criador de esquadrias

Além do catálogo, o **Criador de esquadrias** (Vetra › Criar › Criar esquadria) permite inventar qualquer porta, janela ou painel de cortina:

- comece de uma janela, porta ou painel novo, de um dos 50 modelos prontos (pela **galeria com miniaturas**) ou de um modelo da sua biblioteca;
- clique numa célula e divida em colunas ou linhas quantas vezes quiser (grades, mosaicos, bandeiras, laterais), em 2, 3 ou **N partes**;
- **acrescente folhas**: "+ à esquerda", "+ à direita", "+ faixa acima" (bandeira) ou "+ faixa abaixo"; uma folha de giro ao lado de outra já vem espelhada (par de folhas);
- transforme uma célula em **2 a 6 folhas de correr** (com 4 ou mais, as das pontas ficam fixas) e acrescente mais folhas ao grupo de correr;
- clique com o **botão direito** no desenho para dividir, acrescentar folhas, trocar abertura e preenchimento, mesclar ou remover;
- escolha a **abertura** de cada célula (fixo, giro, maxim-ar, basculante, pivotante, oscilo-batente, correr, porta de giro, vaivém, pivotante, de correr ou passagem);
- escolha o **preenchimento** (vidro com pinázios, painel cego, almofadado em grade (ex.: porta de 6 almofadas = 1 divisão vertical e 2 horizontais), ripado vertical ou horizontal, veneziana, treliça, grade), um fundo de vidro ou painel atrás das ripas e o **material** de cada célula (vidro canelado, fosco, madeira...);
- arraste as divisórias com o mouse, fixe medidas em milímetros ou deixe proporcional;
- topo reto, em arco pleno (com bandeira em leque) ou em arco abatido;
- prévia da família real, validação contínua e desfazer/refazer;
- salve na biblioteca (`%AppData%\Vetra\Modelos`, pode ser uma pasta compartilhada) e gere a família paramétrica.

A família gerada é paramétrica como as do catálogo: cada divisória é um plano cotado, medidas fixas viram parâmetros (`Medida_N`) e as células proporcionais dividem o restante por fórmula.

### Vãos na parede (parede cortina)

**Vetra › Vãos › Vão na parede** cria **tipos de parede cortina** que se embutem na parede hospedeira e a recortam, como o tipo "Abertura" usado nos escritórios: sem grades, sem montantes e com o painel **Vazio** do sistema (tipo "Vetra Vão - Recorte"). Opcionalmente cria também tipos com painéis Vetra para vãos retangulares: requadro, peitoril com pingadeira, soleira, guarnições, derrame, nicho com prateleiras, bancada de passa-prato ou preenchimentos (cobogó, brise, grade, veneziana, vidro fixo), um tipo por espessura de parede.

**Vetra › Vãos › Formato do vão** dá o formato ao recorte: selecione os vãos desenhados e escolha arco pleno, abatido, ogival, de três centros, meia-lua, óculo, topo inclinado, empena, trapézio, losango, hexágono, octógono ou cantos arredondados (com prévia no tamanho real). O Vetra troca o **perfil de elevação** da parede cortina pelo contorno do formato e o Revit recorta a parede hospedeira igual. Funciona também nas suas próprias paredes cortina de abertura. Se mudar o comprimento ou a altura do vão, aplique o formato de novo.

Para usar: **Arquitetura › Parede**, tipo "Vetra Vão - Recorte", desenhe sobre a parede (comprimento = largura do vão, **Altura desconectada** = altura, **Deslocamento da base** = peitoril); depois selecione e use **Formato do vão**.

### Esquadrias na parede cortina

**Vetra › Criar › Esquadria na cortina**: selecione painéis de uma parede cortina (clique ou janela de seleção), escolha a porta, janela ou painel e aplique. O painel vira um elemento de **Porta** ou **Janela** do Revit (aparece nas tabelas de portas e janelas), assume a largura e a altura da célula da grade e recebe os materiais de vidro e montante da própria cortina. **Restaurar painel** volta ao painel original.

### Parâmetros simples

A família gerada tem **só o essencial** (média de 19 parâmetros, antes 65): largura, altura, peitoril, abertura em graus, guarnição/soleira, materiais e dados BIM. O resto (tipo de folha, modelo de maçaneta, peças incluídas, espessuras, perfis, folgas) é escolhido **no gerador** e entra na família como medida fixa:

- **Opções** do gerador: medidas (com botões de tamanhos comuns), desenho (listas com nomes, como "Lisa", "Almofadada", "Alavanca reta"), peças incluídas (caixas de marcar) e materiais;
- **Avançado** (recolhido): todos os parâmetros; marque **Editável no Revit** para manter uma medida construtiva na família;
- **Família completa** (rodapé do gerador ou Configurar): gera com todos os parâmetros editáveis, como até a versão 1.3.

### Ferragens detalhadas

Maçanetas e puxadores com perfis redondos e medidas de catálogo, escolhidos no gerador (**Modelo de maçaneta**): alavanca reta tubular com roseta e espelho de cilindro, alavanca com ponta curvada, puxador tubular Ø32 x 600 com pés, puxador barra e concha embutida. Dobradiças de pino com ponteiras, mola aérea arredondada, barra antipânico com caixas de comando, manopla (cremona) nas janelas de abrir, maxim-ar e basculantes e fecho concha nas de correr. As ferragens aparecem no nível de detalhe **Alto**.

### Abertura em graus e símbolos

Portas de giro e janelas de abrir têm o parâmetro de instância **Abertura** (0° = fechada; até 90°): a folha aparece girada em 3D e na planta. A convenção dos símbolos (as linhas se encontram no lado das dobradiças; seta = correr) está em [`docs/simbolos.md`](docs/simbolos.md) e é conferida por teste em todas as famílias.

## Estrutura

```
src/Vetra.Core      núcleo independente do Revit: fórmulas, receitas, catálogo, validação, especificação (JSON/CSV)
src/Vetra.Revit     add-in: motor de geração de famílias, interface WPF, comandos e faixa de opções
tests/              testes do núcleo (rodam sem Revit)
tools/GerarDoc      gera docs/receitas.md e os exemplos de especificação
tools/Instalador    instalador VetraSetup.exe (um arquivo, com o plugin embutido)
deploy/             manifesto .addin e scripts de instalação para desenvolvedores
docs/               catálogo, ferramentas, receitas e exemplos
```

Ver [`docs/plugin-ferramentas.md`](docs/plugin-ferramentas.md) para a arquitetura e as funções.

## Instalar

1. Baixe o **`VetraSetup.exe`** (um único arquivo, ~1 MB; gerado pelo workflow "Instalador" do GitHub ou por `dotnet build tools/Instalador -c Release`).
2. Feche o Revit e dê dois cliques no `VetraSetup.exe`.
3. Clique em **Instalar** (para o seu usuário, sem administrador) ou marque **Para todos os usuários** (pede administrador).
4. Abra o Revit 2027: a aba **Vetra** aparece na faixa de opções. Na primeira vez o Revit pode avisar que o add-in não é assinado: escolha **Sempre carregar**.

O instalador encontra o Revit 2027, avisa se ele estiver aberto, copia o plugin para a pasta de add-ins e registra o Vetra em **Configurações › Aplicativos** (para desinstalar por lá). Rodar de novo atualiza ou repara. Como o executável não tem assinatura digital, o Windows SmartScreen pode pedir confirmação ("Mais informações › Executar assim mesmo").

Instalação sem janela (TI, vários computadores):

```bat
VetraSetup.exe /silent
```

```bat
VetraSetup.exe /silent /allusers
```

```bat
VetraSetup.exe /uninstall /silent
```

`/allusers` instala em `%ProgramData%` (exige administrador); `/removerdados` na desinstalação apaga também `%AppData%\Vetra` (configurações e biblioteca de esquadrias). Código de saída 0 = sucesso; o registro fica em `%TEMP%\Vetra-instalador.log`.

### Compilar a partir do código (desenvolvedores)

Requisito: SDK do .NET 10. As referências da API do Revit vêm do pacote NuGet `Nice3point.Revit.Api` 2027.

```powershell
dotnet build tools/Instalador -c Release
```

Esse comando compila o plugin em Release e gera `tools/Instalador/bin/Release/net48/VetraSetup.exe` com o plugin embutido. A versão vem de `Directory.Build.props` (igual a `CatalogoVetra.Versao`, conferido por teste). Para instalar direto da pasta de compilação, sem instalador: `powershell -ExecutionPolicy Bypass -File deploy/Instalar.ps1`.

Para rodar os testes do núcleo (Windows, macOS ou Linux):

```bash
dotnet test tests/Vetra.Core.Tests
```

## Uso

1. **Vetra › Gerar › Porta / Janela / Claraboia / Parede cortina** ou **Vetra › Vãos** abre o gerador filtrado. **Biblioteca** abre todos os modelos.
2. Para um modelo próprio, use **Personalizar no criador** ou **Criar esquadria**. Filtre por movimento, número de folhas, material, **tipo de imóvel**, uso, recurso e faixa de largura (ou busque por palavra, como "hospital", "cela", "muro" ou "NBR 9050"). A pré-visualização mostra elevação e planta em corte e acompanha os valores e o tipo selecionado.
3. Na aba **Opções**, ajuste medidas, desenho, peças e materiais; na aba **Tipos**, os tamanhos (ou **Tamanhos comuns**, ou um CSV).
4. **Validar** confere fórmulas, cotas e perfis em todos os tipos, antes de abrir o Revit.
5. **Gerar família** cria o `.rfa`, salva e, se marcado, carrega no projeto. O relatório mostra o tempo de cada etapa (o teste de flexão de todos os tipos é opcional, em **Configurar**).
6. Para alterar depois: selecione a peça no projeto e use **Editar família**. A especificação gravada na família é reaberta e a família é regenerada no lugar.

Outros comandos:

- **Gerar catálogo**: gera as 345 famílias de uma vez (as que não mudaram desde a última vez vêm do cache, na hora).
- **Vão na parede** e **Formato do vão**: tipos de parede cortina que recortam a parede e formato do recorte pelo perfil (ver acima).
- **Atualizar famílias**: regenera todas as famílias Vetra do projeto com a versão instalada, a partir da especificação gravada em cada uma, e recarrega no lugar.
- **Numerar**: marcas de portas e janelas em sequência (P01, J01), por pavimento (P1.01) ou por tipo (P1, J1).
- **Criar esquadria**: criador de esquadrias personalizadas (ver acima).
- **Esquadria na cortina** e **Restaurar painel**: trocam painéis de parede cortina por portas e janelas Vetra e vice-versa.
- **Guarda-corpo**: gerador filtrado em guarda-corpos e corrimãos.
- **De arquivo JSON**: gera a partir de especificações (exemplos em [`docs/exemplos`](docs/exemplos)).
- **Validar família**: testa os tipos de uma família carregada.
- **Relatório de tipos**: gera um CSV com todos os tipos Vetra do projeto.
- **Tabelas**: cria quadros de portas, janelas/claraboias, vãos e painéis com abertura, folhas, materiais, vidro, fogo, acústica, transmitância e classificação.
- **Shaft**: cria um shaft nativo (retangular ou circular) entre dois níveis, clicando o centro na planta.
- **Configurar**: pastas de templates e de saída, templates específicos por modelo, idioma dos parâmetros (português ou inglês), prefixo, parâmetros compartilhados e unidade da interface (mm, cm, m ou pol).

## Como a família fica paramétrica

O núcleo descreve cada família como uma **receita**: parâmetros, planos e formas.

- Cada **plano** fica a uma distância de outro plano (ou da origem), e essa distância é uma fórmula. No Revit, vira uma cota entre os dois planos rotulada com um parâmetro de fórmula (`Cota_###`); distâncias fixas viram cotas travadas (sem parâmetro) e planos de posição fixa não recebem cota.
- Antes de gerar, o **simplificador** troca as medidas construtivas por constantes (`80mm` dentro das fórmulas), apaga as peças de opções desligadas, funde planos coincidentes e faz cada plano depender de um único parâmetro. Um teste confere, família por família e tipo por tipo, que a geometria simplificada é idêntica à original.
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
| Núcleo (fórmulas, 345 receitas, formatos de vão, simplificador, ferragens, ângulo de abertura, símbolos, vãos de parede cortina, validação, JSON/CSV, miniaturas, traduções, criador de esquadrias) | 1918 testes automatizados passando, incluindo os contornos dos 14 formatos de vão, a equivalência geométrica das 345 famílias simplificadas, a auditoria dos símbolos e 400 esquadrias geradas ao acaso no criador |
| Cobertura do `docs/catalogo.md` (seções 1 a 5) | 100%, verificada por teste |
| Miniaturas das 345 famílias | geradas e conferidas visualmente (ver galeria) |
| Add-in contra a API do Revit 2027 | compila sem erros e sem avisos (`net10.0-windows`) |
| Execução dentro do Revit | **ainda não testada** (o ambiente de desenvolvimento não tem Revit) |

O motor foi escrito para ser rápido sem perder a família quando algo falha:

- planos, formas e símbolos são criados **em lotes** (uma transação e uma regeneração por lote); se um lote falhar, ele é dividido ao meio até isolar a peça problemática, que é refeita sozinha;
- se o travamento de uma forma falhar, ela é recriada sem travamento e o relatório registra o caso;
- opcionalmente (Configurar), cada tipo é testado (flexão) e os tipos que falham aparecem no relatório.

Pontos a conferir no primeiro teste no Revit 2027:

1. **Templates em português**: a busca automática procura os nomes em inglês e português. Se não encontrar, indique a pasta ou o arquivo em **Configurar**.
2. **Origem das janelas**: o motor usa a base da abertura do template como peitoril.
3. **Claraboias**: usam o template baseado em face e tentam a categoria Janelas. Se o Revit não aceitar, ficam como Modelo genérico (registrado no relatório).
4. **Formas com arcos e inclinações** (janelas especiais, domos, pirâmides, shed): o travamento de arestas e as cotas de raio são feitos por melhor esforço. Verifique no relatório quais formas ficaram sem travamento.
5. **Recortes com vazio** (formas especiais, porta embutida, claraboias): o motor liga o vazio ao hospedeiro. Se não conseguir, mantém a abertura retangular do template e avisa.
6. **Desempenho**: a família simplificada tem em média 69 planos e 22 formas (na 1.3 eram 111 e 52; a 1.5 acrescentou ferragens, batedor, baguetes e molduras no nível de detalhe alto), criados em lotes. Gerar de novo a mesma família vem do cache, sem abrir o Revit de famílias. O relatório traz o tempo de cada etapa.
13. **Vãos de parede cortina**: o tipo é duplicado de uma parede cortina do projeto (ligando "Embutir automaticamente", sem grades e sem montantes) e usa o painel Vazio do sistema. Se o projeto não tiver parede cortina ou o painel Vazio, copie-os de um projeto de template arquitetônico (ou use o seu tipo "Abertura"). **Formato do vão** edita o perfil da parede cortina pela API de esboço (SketchEditScope); confira no primeiro uso que o recorte acompanha o formato.
12. **Ferragens redondas e folha aberta**: os cilindros das ferragens são travados pelas arestas, sem cota de raio; a folha aberta gira por planos com fórmulas de seno e cosseno do parâmetro **Abertura**. Confira no primeiro teste que mudar a largura leva a maçaneta junto e que mudar a Abertura gira a folha.
7. **Famílias baseadas em parede** (nichos e passagem de tubulação) e **vãos em laje**: confira se o recorte acompanha a face e a espessura da parede (o parâmetro de instância `Parede_Espessura` posiciona o nicho).
8. **Esquadria na cortina**: a troca usa a mesma operação do seletor de tipos do Revit (trocar o tipo do painel por um tipo de porta ou janela de parede cortina). Confira no primeiro uso que a esquadria assumiu o tamanho da célula e aparece na tabela.
9. **Guarda-corpos**: são modelos genéricos baseados em face (as famílias carregáveis da categoria Guarda-corpos do Revit são balaústres de um tipo de guarda-corpo e não podem ser colocadas sozinhas). O comando **Tabelas** cria um quadro só de guarda-corpos.
10. **Cancela e alçapão**: são baseados em face e tentam a categoria Portas. Se o Revit não aceitar, ficam como Modelo genérico (registrado no relatório).
11. **Parâmetros compartilhados**: o Vetra usa o arquivo `%AppData%\Vetra\Vetra_ParametrosCompartilhados.txt` durante a geração e restaura o arquivo original do Revit em seguida.

Ao testar, envie o relatório exibido ao final da geração (também salvo como `.txt` na pasta de saída). Ele lista exatamente o que precisa de ajuste.

## Adicionar um modelo

1. Crie uma receita em `src/Vetra.Core/Catalogo/` usando `ReceitaBuilder` e as peças de `Pecas.cs`.
2. Rode `dotnet test`: o validador confere a receita em todos os tipos.
3. Rode `dotnet run --project tools/GerarDoc` para atualizar `docs/receitas.md`.
