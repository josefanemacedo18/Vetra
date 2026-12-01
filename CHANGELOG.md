# Histórico de versões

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
