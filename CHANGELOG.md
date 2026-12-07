# Histórico de versões

## 1.5.2

### Vãos com formato de verdade
- No teste, o vão "em arco" saiu retangular: o recorte da parede cortina é sempre o retângulo dela, e os painéis que deveriam devolver a parede nos cantos não apareceram.
- Nova abordagem: o **perfil de elevação** da parede cortina embutida recebe o contorno do formato e o Revit recorta a parede hospedeira igual. É o comportamento documentado da parede cortina embutida e funciona com o painel Vazio do sistema, sem geometria de família.
- Comando **Formato do vão**: arco pleno, arco abatido, ogival, três centros (asa de cesto), meia-lua, óculo, topo inclinado, empena, trapézio, losango, hexágono, octógono e cantos arredondados, com prévia no tamanho real e opções (flecha, empena, desnível, raio, cantos de baixo). Funciona nos vãos Vetra e em qualquer parede cortina embutida, como o tipo "Abertura". Para mudar o tamanho, reaplique o formato.
- **Vão na parede** passa a criar o tipo "Vetra Vão - Recorte" (painel vazio) e a abrir a ferramenta Parede com ele. Os painéis com cantos devolvidos (arcos, óculo, cantos arredondados, topo inclinado, empena, losango, nicho em arco) saíram do catálogo; os painéis de vão retangular (requadro, peitoril, soleira, guarnições, derrame, nicho, passa-prato, cobogó, brise, grade, veneziana, vidro fixo) continuam.
- Se o tipo de uma parede cortina tiver vidro ou outro painel, Formato do vão a troca para o tipo de recorte (opcional).

## 1.5.1

### Vãos de parede cortina corrigidos (recorte de verdade)
- **Causa do erro**: a geometria dos painéis de parede cortina não acompanhava o tamanho desenhado. Largura e Altura eram parâmetros comuns com valor padrão e a geometria partia do centro do painel; por isso o arco subia além do recorte e as ombreiras ficavam para dentro.
- **Correção no motor**: nos painéis de parede cortina, Largura e Altura agora são **parâmetros de relatório cotados entre as bordas do template** (esquerda, direita, base e topo), que o Revit move conforme a parede cortina desenhada. Toda a geometria é medida a partir da borda esquerda e da base (e não do centro). Vale também para as esquadrias aplicadas na parede cortina.
- **Vãos como recorte puro**: requadro, soleira e peitoril vêm desligados. O retangular é só o recorte, como o tipo "Abertura". Nos formatos especiais, o painel apenas devolve a parede nos cantos (arcos, óculo, triângulos), com a espessura e o material da parede selecionada.
- Novos formatos: **topo inclinado**, **empena (topo triangular)** e **losango** (21 modelos de vão).
- Óculo: o diâmetro segue a largura (desenhe o vão quadrado).

## 1.5.0

### Vãos como parede cortina
- Os vãos de passagem, de janela, óculo, nichos, passa-prato, grelha e cobogó deixaram de ser famílias de porta ou janela (que entravam nas tabelas de esquadrias). Agora são **tipos de parede cortina** que se embutem na parede e a recortam, desenhados com a ferramenta Parede, como o tipo "Abertura".
- Comando **Vão na parede**: escolha os modelos e as espessuras de parede. O Vetra gera o painel, cria os tipos "Vetra Vão - ..." (embutir automaticamente, sem grades, sem montantes) e abre a ferramenta Parede com o primeiro tipo.
- 18 modelos de vão: retangular; passagem com guarnição e soleira; janela com peitoril e pingadeira; arco pleno, abatido e ogival; janela em arco; óculo; derrame (ombreiras chanfradas); cantos arredondados; nicho retangular e em arco com prateleiras; passa-prato com bancada; cobogó modulado; brise vertical; grade fixa; veneziana de ventilação; vidro fixo sem caixilho.
- Requadro, peitoril e soleira continuam como opções sim/não no tipo do painel.
- Os vãos de instalação (duto, tubulação, laje, ar-condicionado, portinholas) continuam como antes, no botão **Vãos de instalação**.

### Catálogo (327 → 352 famílias)
- **Guarda-corpos (+9)**: vidro com corrimão de madeira, vidro com pinças em montantes redondos, chapa expandida, policarbonato, cabos de aço verticais, PVC com balaústres, ripado horizontal, alvenaria com rufo e pingadeiras, concreto aparente com chanfro.
- **Criador (+10 modelos)**: porta minimalista de alumínio preto, porta industrial com pinázios, porta de correr industrial de 2 folhas, porta pivotante ripada, porta de vidro canelado com quadro preto, janela de correr de perfil fino, janela industrial com basculante central, janela de giro com brise lateral, pivotante horizontal grande e panorâmica com maxim-ar.

### Modelagem mais refinada (nível de detalhe alto)
- Batedor (rebaixo) no batente das portas de giro, onde a folha encosta.
- Guarnição moldurada com degrau junto ao vão.
- Baguetes em volta dos vidros das janelas e das portas de vidro.

### Ferramentas
- **Cache de geração**: gerar de novo uma família sem mudanças reaproveita o arquivo na hora (vale para Gerar catálogo e Atualizar famílias).
- **Colocar ao gerar**: depois de gerar uma família, o Revit já entra no modo de colocação (pode desligar em Configurar).
- **Atualizar famílias**: regenera todas as famílias Vetra do projeto com a versão instalada e recarrega no lugar.
- **Numerar**: marcas de portas e janelas em sequência, por pavimento ou por tipo.
- Configurar ganhou as opções de cache e de colocação automática.

### Observação
- Famílias de vão das versões anteriores (VAO-PAS-*, VAO-PAR-*, VAO-NIC-*, VAO-PPR, VAO-VEN, VAO-COB) continuam funcionando no projeto, mas não são mais editáveis nem atualizáveis pelo Vetra; troque-as pelos novos vãos de parede cortina.

## 1.4.2

### Instalador
- Ao atualizar, aparecia "O acesso ao caminho ...\\AppData\\Local\\Vetra\\Instalador\\VetraSetup.exe foi negado" e a atualização parava. A cópia do instalador usada para desinstalar pelo Windows podia estar somente leitura ou em uso. Agora o atributo é retirado; se o arquivo estiver em uso, ele é renomeado e substituído; e, se mesmo assim não der, a atualização termina normalmente e o registro aponta para o instalador atual.
- Arquivos do plugin e pastas marcados como somente leitura também são substituídos e apagados (atualizar e desinstalar).

## 1.4.1

### Correções
- Clicar numa família do catálogo no gerador mostrava "O elemento especificado já é o filho lógico de outro elemento" e o Revit fechava. O seletor de tipo da aba Opções era reaproveitado a cada troca de família sem sair do formulário anterior; agora ele é desconectado antes.
- Proteção nas janelas do Vetra: um erro inesperado na interface passa a ser mostrado numa mensagem (e salvo em `%AppData%\Vetra\erros.log`) em vez de chegar ao Revit e encerrar o programa.

## 1.4.0

### Parâmetros simples
- A família gerada tem só o essencial: em média **19 parâmetros** (antes 65). Largura, altura, peitoril, abertura em graus, guarnição, soleira e peitoril externo, materiais e dados BIM continuam editáveis no Revit.
- Tipo de folha, modelo de maçaneta, peças incluídas, espessuras, perfis e folgas são escolhidos no gerador e entram como medidas fixas (`80mm` nas fórmulas).
- Opções desligadas não geram geometria; planos coincidentes são fundidos. Teste de equivalência confere, para as 327 famílias e todos os tipos, que a geometria é idêntica à da família completa.
- **Família completa** (gerador ou Configurar) mantém todos os parâmetros, como antes; **Editável no Revit** (aba Avançado) mantém só os que você escolher.
- Dados pouco usados (URL, código do fabricante, fator solar, usos indicados) vão para os parâmetros nativos do Revit; **Dados completos** em Configurar os mantém.

### Geração muito mais rápida
- Planos, formas e símbolos em **lotes** (uma transação e uma regeneração por lote, com divisão automática do lote quando algo falha), em vez de uma transação por peça.
- Distâncias fixas viram cotas travadas (sem parâmetro); planos de posição fixa não recebem cota; planos do template (esquerda, direita, topo) são reaproveitados; extrusões de espessura fixa não travam a face oposta; arcos de raio fixo não recebem cota de raio.
- Média de **53 planos e 14 formas** por família (antes 111 e 52).
- Teste de flexão de todos os tipos passou a ser opcional (Configurar); o relatório mostra o tempo de cada etapa.

### Ferragens detalhadas
- Maçanetas com 5 modelos (parâmetro **Modelo de maçaneta**): alavanca reta tubular com roseta e espelho de cilindro, alavanca com ponta curvada, puxador tubular Ø32 x 600, puxador barra e concha embutida. O padrão segue a abertura (concha nas de correr, puxador tubular nas pivotantes e de vidro).
- Dobradiças de pino Ø14 com ponteiras, mola aérea arredondada com braço, barra antipânico com caixas de comando.
- Janelas: manopla (cremona) nas de abrir, oscilo-batente, maxim-ar e basculante; fecho concha nas de correr e guilhotina.

### Abertura em graus
- Parâmetro de instância **Abertura** (0° a 90°) nas portas de giro, janelas de abrir e portas de giro do criador: 0° mostra a folha fechada e detalhada; acima de 3°, a folha aparece girada no ângulo pedido, em 3D e na planta.
- O validador confere as cotas com a abertura em 0°, 45° e 90° em todos os tipos.

### Símbolos
- Convenção única, explicada em `docs/simbolos.md` e na janela do gerador: as linhas se encontram no lado das dobradiças (ou do eixo); seta = correr.
- Oscilo-batente: o tombar virou um "V" pequeno junto à base (os dois "V" grandes formavam um "X").
- Teste que confere, em todas as famílias, que o vértice do símbolo está no lado das dobradiças da mesma folha.

### Gerador
- Aba **Opções** com medidas, botões de tamanhos comuns, desenho em listas com nomes, peças em caixas de marcar e materiais; todos os parâmetros em **Avançado** (recolhido).
- Botão **Tamanhos comuns** na aba Tipos; resumo do tamanho da família que será gerada.

### Criador de esquadrias
- **Mais folhas**: "+ à esquerda", "+ à direita", "+ faixa acima", "+ faixa abaixo" (folhas de giro vizinhas já vêm espelhadas), **2 a 6 folhas de correr** e divisão em **N** colunas ou linhas.
- Menu do **botão direito** no desenho e **galeria** visual de modelos com miniaturas.
- **Almofadas em grade** (portas de 4 e 6 almofadas), com aviso quando não cabem.
- 6 modelos novos (40 no total): porta de 6 almofadas, porta de 4 almofadas horizontais, porta dupla colonial com bandeira, porta de correr de 4 folhas com bandeira, janela de correr de 4 folhas com bandeira e janela colonial de abrir com pinázios.

### Correções
- Fórmulas com sinal antes de potência são impressas como `-(x ^ 2)` (o Revit e outras calculadoras divergem na precedência).

## 1.3.0

### Criador de esquadrias (novo)
- Editor visual: divisão livre em colunas e linhas, abertura e preenchimento por célula, materiais por célula, divisórias arrastáveis, medidas fixas ou proporcionais, topo em arco pleno (com leque) ou abatido, desfazer/refazer, prévia da família real e validação contínua.
- Portas, janelas e painéis de parede cortina; folhas de giro, maxim-ar, basculante, pivotantes, oscilo-batente, de correr (em trilhos), portas de giro, vaivém, pivotantes e de correr; preenchimentos de vidro com pinázios, cego, almofadado, ripado vertical e horizontal, veneziana, treliça e grade, com fundo de vidro ou painel.
- Biblioteca de modelos do usuário (`.vetra.json`), importação e exportação; **Editar família** reabre o criador.
- 34 modelos prontos (portas, janelas, divisórias e esquadrias de cortina).

### Parede cortina
- **Esquadria na cortina**: troca painéis selecionados por portas, janelas ou painéis Vetra (reconhecidos nas tabelas de portas e janelas), com os materiais de vidro e montante da cortina.
- **Restaurar painel**: volta ao painel original.
- Famílias de cortina com materiais por instância e registro do painel substituído.

### Guarda-corpos (nova categoria, 17 famílias)
- Vidro (perfil U, spigots, fixação lateral, montantes de inox, escada, curvo), barras verticais (reto e escada), tubos horizontais, cabos de aço, tela, chapa perfurada, ripado de madeira, balaústres torneados, ferro forjado, mureta com gradil e corrimão duplo de parede.
- Comprimento de instância (montantes, painéis e barras se redistribuem), verificação de altura mínima (NBR 14718) e de vão livre entre elementos.
- Quadro de guarda-corpos no comando **Tabelas**.

### Portões (+13)
- Brise de lâminas inclinadas, vidro com quadro de alumínio, barras com lanças, arqueado, madeira com mão-francesa, porteira tubular, chapa perfurada, misto, ripas horizontais, alambrado, correr suspenso, telescópico e pivô central.

### Instalação
- **Instalador `VetraSetup.exe`**: um único arquivo (~1 MB, .NET Framework 4.8 já presente no Windows) com o plugin embutido. Encontra o Revit 2027, avisa se ele estiver aberto, instala para o usuário (sem administrador) ou para todos os usuários, registra o Vetra em Configurações › Aplicativos, atualiza, repara e desinstala (mantendo ou apagando a biblioteca do usuário).
- Modo silencioso para TI: `/silent`, `/allusers`, `/uninstall`, `/removerdados`, `/revit:2027`.
- Workflow do GitHub que testa e gera o instalador a cada envio (e publica numa release nas tags `v*`).
- Versão única em `Directory.Build.props`, conferida contra a versão do catálogo por teste.

### Correções
- O guarda-corpo de balaústres vinha com 1,00 m de altura; agora 1,10 m (mínimo da NBR 14718).
- Tipos de famílias sem largura (guarda-corpos) recebiam nome " x 1100"; agora "Altura 1100".

## 1.2.0

### Catálogo (191 → 257 famílias), para todo tipo de imóvel
- **Portões e fachada de muro (+10)**: portão social de pedestre, correr de 2 folhas, deslizante autoportante (sem trilho), pivotante automático com motores de braço, articulado (sanfonado), cancela de estacionamento, portão industrial com postigo, portão social de muro com pilares, portão de garagem de muro e conjunto de muro (garagem + social + pilares). Todos os portões ganharam preenchimento paramétrico (barras, chapa cega, lambril, gradil, ripado), postigo e pilares com chapéu, cobertura de entrada, caixa de correspondência e interfone.
- **Entrada e fachada (+4)**: social pivotante com puxador vertical, porta com grade de segurança externa, entrada envidraçada com laterais e bandeira (storefront), porta de serviço.
- **Comerciais e industriais (+8)**: enrolar transvision/microperfurada, vidro temperado de correr (kit aparente), cortina de tiras de PVC, porta rápida de lona, guilhotina industrial, corta-fogo de correr com contrapeso, doca com abrigo, niveladora e para-choques, camarão de vidro de 6 folhas.
- **Saúde, educação e acessibilidade (+9)**: porta de leito (folha e meia, bate-maca), hermética de correr (centro cirúrgico), radiológica de giro e de correr, frigorífica de giro e de correr, sala limpa, sala de aula e porta acessível NBR 9050 (vão livre calculado e verificado, puxador horizontal, proteção de 40 cm).
- **Segurança, hotelaria e estilos (+12)**: cela em chapa (guichê e visor) e em grade, vidro blindado, giratória detectora de metais, quarto de hotel (corta-fogo, acústica, olho mágico), porta de comunicação entre quartos, vaivém inox, colonial almofadada, shoji, fusuma, ferro forjado com arabescos, art déco.
- **Janelas (+12)**: fita contínua, basculante industrial com haste, veneziana industrial, guichê/bilheteria blindada com passa-documentos e fala-escuta, sala de aula, limitador de abertura, persiana entre vidros, acústica, cela gradeada, colonial de guilhotina, colonial de giro com escuros, treliça (rótula/muxarabi).
- **Claraboias (+1)**: abóbada zenital contínua em policarbonato.
- **Parede cortina (+4)**: structural glazing, pele de vidro com tampas, painel fotovoltaico (BIPV), muxarabi.
- **Vãos (+6)**: ar-condicionado com suporte e dreno, portinhola de inspeção, caixa de correspondência embutida, nicho de medidores com visor, portinhola pet, cobogó.
- **Todas as portas**: chapa de proteção contra impacto e faixa bate-maca opcionais, com material próprio.

### Ferramentas
- **Tipo de imóvel**: filtro no gerador, indicação na descrição do modelo, busca por tipo de imóvel e parâmetro `Usos_Indicados` nas famílias e nas tabelas.
- Largura máxima das portas e portões ampliada para 12 m.

### Correções
- A porta acessível herdava tipos de 600, 700 e 900 mm, que não atendem o vão livre de 0,80 m; agora tem tipos de 1000, 1100 e 1200 mm, verificados por teste.

## 1.1.0

### Catálogo (130 → 191 famílias)
- **Portas (+14)**: camarão 2 e 4 folhas, holandesa, com painel lateral (1 e 2 lados), corta-fogo (PCF) 1 e 2 folhas, acústica, celeiro 1 e 2 folhas, elevar e correr 2 e 4 folhas, correr empilhável 6 folhas, alçapão de piso/forro. Novos tipos de folha em todas as portas de 1 e 2 folhas: palheta, lambril, ripada e meio vidro.
- **Janelas (+17)**: bay window 30°, 45° e 90° (box bay), bow window, palladiana, rosácea, lanceta, sobrancelha, clerestório, saída de emergência, correr 6 folhas, integrada de giro com persiana, maxim-ar 3 folhas e sobreposta, fixa com basculante, dobrável, envidraçamento de sacada. Guarda-corpo de vidro em todas as janelas de parede.
- **Claraboias (+7)**: escotilha de telhado, exaustor de fumaça (SHEV/AOV), cobertura de átrio de duas e de quatro águas, monitor de galpão, domo de base quadrada, janela de telhado pivotante.
- **Parede cortina (+8)**: spandrel, shadow box, painel com brise, janelas basculante e oscilo-batente, portas de correr, pivotante e automática.
- **Vãos (nova categoria, 15 famílias + comando)**: passagens retangular, arco pleno, arco abatido e ogival; vãos de janela retangular, em arco e óculo; nichos retangular e em arco; passa-prato; grelha de ventilação; passagens de duto e de tubulação; vãos retangular e circular em laje/forro/telhado; comando **Shaft** multipavimento.
- **Verga e contraverga** paramétricas em portas, janelas e vãos.

### Ferramentas
- Filtros no gerador (movimento, folhas, material, uso, recurso, faixa de largura) e busca por várias palavras.
- Pré-visualização (elevação + planta em corte) que acompanha a edição e o tipo selecionado; galeria com as 191 miniaturas em `docs/galeria.md`.
- Dados BIM: OmniClass, UNIFORMAT II (também no código de montagem nativo), campo NBR 15965, fabricante, modelo, código e URL; identidade nativa preenchida.
- Parâmetros compartilhados com GUID estável e comando **Tabelas** (quadros de portas, janelas/claraboias, vãos e painéis).
- Nomes de parâmetros em português ou inglês, com prefixo opcional; unidade da interface em mm, cm, m ou polegadas.
- Catálogo em cache (protótipos clonados): o gerador abre e troca de modelo sem esperar; testes de 53 s para 2 s.

### Correções
- Remover um tipo na tabela e depois gerar causava erro (linha excluída do `DataTable` ainda era lida).
- Tipos com nomes repetidos eram aceitos.
- "Exportar CSV" gravava no formato regional e na unidade da tela, que a importação não lia; agora exporta em milímetros com ponto decimal.
- Erros do Revit sem solução automática podiam abrir um diálogo no meio da geração; agora a etapa é desfeita e registrada no relatório.
- A guilhotina tinha um fecho a mais na folha superior.
- A pré-visualização confirmava a célula que ainda estava sendo editada.

## 1.0.0
- Primeira versão: 130 famílias paramétricas, motor de geração no Revit 2027, interface WPF, especificação JSON e CSV de tipos.
