# Histórico de versões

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
