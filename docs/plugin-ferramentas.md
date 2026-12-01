# Vetra — Ferramentas e funções do plugin

Add-in para o Revit 2027 (.NET 10) que gera **famílias paramétricas reais** de portas, janelas, claraboias, componentes de parede cortina e vãos.

- Catálogo de requisitos: [`catalogo.md`](catalogo.md)
- Índice das receitas implementadas: [`receitas.md`](receitas.md)
- Galeria com as miniaturas: [`galeria.md`](galeria.md)

---

## 1. Arquitetura

| Projeto | Responsabilidade | Roda sem Revit |
|---|---|---|
| `Vetra.Core` | Motor de fórmulas (sintaxe do Revit, unidades), modelo de receitas, `ReceitaBuilder`, peças reutilizáveis, catálogo, validador, especificação JSON e CSV de tipos | Sim |
| `Vetra.Revit` | Motor de geração (`GeradorFamilia`, `ContextoFamilia`), interface WPF, comandos, faixa de opções e configuração | Não |
| `Vetra.Core.Tests` | Testes do motor de fórmulas e validação de todas as receitas em todos os tipos | Sim |
| `tools/GerarDoc` | Gera `receitas.md` e os exemplos de especificação | Sim |
| `tools/Instalador` | Instalador `VetraSetup.exe` com o plugin embutido (instala, atualiza, repara e desinstala; modo silencioso) | Compila em qualquer sistema; roda no Windows |
| `deploy/` | `Vetra.addin`, `Instalar.ps1`, `Desinstalar.ps1` | — |

Fluxo de geração:

```
Especificação (JSON) → Receita (núcleo) → Validador (todos os tipos)
   → template .rft → parâmetros → planos cotados e rotulados → formas travadas
   → vazios e recortes → símbolos 2D → tipos → teste de flexão → .rfa → carregar no projeto
```

---

## 2. Faixa de opções (aba "Vetra")

### Painel "Gerar"
| Botão | Função |
|---|---|
| **Porta** | Gerador filtrado em portas e portões (127 modelos) |
| **Janela** | Gerador filtrado em janelas (90 modelos) |
| **Claraboia** | Gerador filtrado em claraboias (36 modelos) |
| **Parede cortina** | Painéis, janelas e portas de parede cortina (30 modelos) |
| **Guarda-corpo** | Guarda-corpos e corrimãos (17 modelos) |

### Painel "Criar"
| Botão | Função |
|---|---|
| **Criar esquadria** | Criador de esquadrias personalizadas (porta, janela ou painel de cortina) por divisão de células |
| **Esquadria na cortina** | Troca painéis selecionados de parede cortina por portas, janelas ou painéis Vetra, com os materiais da cortina |
| **Restaurar painel** | Volta esquadrias aplicadas na cortina ao painel original |

### Painel "Vãos"
| Botão | Função |
|---|---|
| **Vãos** | Passagens, vãos de janela, óculo, nichos, passa-prato, grelha, passagens de duto e tubulação, vãos em laje, ar-condicionado, inspeção, caixa de correio, medidores, pet, cobogó (21 modelos) |
| **Shaft** | Shaft nativo multipavimento (retangular ou circular) entre dois níveis |

### Painel "Catálogo"
| Botão | Função |
|---|---|
| **Biblioteca** | Todos os modelos, com busca e filtros |
| **Gerar catálogo** | Gera as 321 famílias com os tipos padrão (opcionalmente carrega no projeto) |
| **De arquivo JSON** | Gera a partir de uma ou várias especificações JSON |

### Painel "Ferramentas"
| Botão | Função |
|---|---|
| **Editar família** | Lê a especificação gravada na família selecionada, reabre o gerador e regenera no lugar |
| **Validar família** | Abre a família selecionada, testa a flexão de todos os tipos e confere a especificação |
| **Relatório de tipos** | CSV com todas as famílias e tipos Vetra do projeto e a quantidade de instâncias |
| **Tabelas** | Quadros de portas, janelas/claraboias, vãos e painéis com os parâmetros compartilhados do Vetra |

### Painel "Configuração"
| Botão | Função |
|---|---|
| **Configurar** | Pasta de templates, pasta de saída, carregar no projeto, testar tipos, template específico por modelo, idioma e prefixo dos parâmetros, parâmetros compartilhados, unidade da interface |
| **Sobre** | Versão e quantidade de modelos por categoria |

### Janela do gerador
- Lista do catálogo com filtro por categoria, busca por palavras (nome, código, etiquetas como "bay window", "PCF", "camarão") e filtros por movimento, número de folhas, material, **tipo de imóvel** (residencial, comercial e varejo, corporativo, industrial e logística, saúde, educacional, hotelaria, institucional, segurança, histórico e estilos), uso, recurso e faixa de largura.
- Pré-visualização vetorial: elevação vista do lado interno e planta em corte (portas a 1,20 m, janelas a meia altura), atualizada com os valores editados e com o tipo selecionado.
- Aba **Parâmetros**: todos os parâmetros editáveis, com unidade, grupo e descrição.
- Aba **Tipos**: tabela de tipos (adicionar, remover, adicionar coluna, importar e exportar CSV).
- **Validar**: confere todas as fórmulas, cotas e perfis em todos os tipos antes de gerar.
- **Gerar família**: com pasta de saída e opção de carregar no projeto.

---

## 3. Especificação (JSON)

```json
{
  "ReceitaId": "POR-GIR-1",
  "NomeFamilia": "Porta Interna Visor 80",
  "Valores": { "Tipo_Folha": 2 },
  "Textos": { "Material_Folha": "Madeira carvalho" },
  "Tipos": [
    { "Nome": "P1 - 0700 x 2100", "Valores": { "Largura": 700 } },
    { "Nome": "P2 - 0800 x 2100", "Valores": { "Largura": 800 } }
  ]
}
```

| Campo | Descrição |
|---|---|
| `ReceitaId` | Código do modelo (ver `receitas.md`) |
| `NomeFamilia` | Nome da família e do arquivo `.rfa` |
| `Valores` | Padrões numéricos alterados (mm, graus, inteiros; sim/não = 1/0) |
| `Textos` | Materiais (por nome) e parâmetros de texto |
| `Tipos` | Tipos da família; omitido = tipos padrão do modelo |

A especificação é gravada no parâmetro `Vetra_Especificacao` de cada família, junto com `Vetra_Receita` e `Vetra_Versao`.

O CSV de tipos tem a coluna `Nome` seguida de colunas com nomes de parâmetros. Aceita separador `;` ou `,` e decimal com vírgula ou ponto.

---

## 4. Núcleo (`Vetra.Core`)

| Componente | Função |
|---|---|
| `Expressao` | Analisa, imprime de forma canônica (combina termos lineares) e avalia fórmulas com unidades; aponta construções incompatíveis com o Revit |
| `ReceitaBuilder` | Cria parâmetros, planos (`X/Y/Z`, relativos a outro plano), caixas, extrusões com furos, revoluções, misturas, arcos e tipos |
| `Pecas` | Molduras, vidros, divisões, lâminas, barras, símbolos de abertura e giro |
| `Portas`, `Janelas`, `Claraboias`, `Cortina` | Geradores de receitas e o catálogo de cada grupo |
| `CatalogoVetra` | Registro e criação de receitas por código |
| `AvaliacaoReceita` | Valores de parâmetros e posições de planos para um tipo |
| `ValidadorReceita` | Validação completa por tipo |
| `EspecificacaoFamilia`, `CsvTipos` | Serialização e aplicação de especificações e tabelas de tipos |

### Convenção de eixos
- **Portas e janelas**: X ao longo da parede, Y através da parede (+Y = face externa), Z a partir do piso (portas) ou do peitoril (janelas).
- **Claraboias**: X = Largura, Y = Comprimento, Z perpendicular à face hospedeira. O template baseado em face acompanha a inclinação do telhado.
- **Parede cortina**: X e Z no plano do painel; Largura e Altura vêm da grade (parâmetros de relatório).

---

## 5. Motor Revit (`Vetra.Revit/Motor`)

| Etapa | O que faz | API do Revit |
|---|---|---|
| Template | Localiza o `.rft` (português ou inglês, métrico ou imperial) ou usa o definido em Configurar | `Application.NewFamilyDocument` |
| Preparar | Categoria, vistas, origens (plano central, centro da parede com +Y externo, nível, peitoril ou base do painel) | `Family.FamilyCategory`, `Wall.Orientation`, `Opening.BoundaryRect` |
| Parâmetros | Cria ou mapeia os nativos (Largura, Altura, Peitoril), define valores, fórmulas e materiais | `FamilyManager.AddParameter`, `SetFormula`, `Set`, `Material.Create` |
| Planos | Um plano por posição, cota até o plano base e rótulo com parâmetro de fórmula `Cota_###` | `NewReferencePlane`, `NewDimension`, `Dimension.FamilyLabel` |
| Formas | Extrusões (esboço hospedado no plano inicial), revoluções e misturas | `SketchPlane.Create`, `NewExtrusion`, `NewRevolution`, `NewBlend` |
| Travamento | Faces alinhadas e travadas nos planos, arestas de vértices inclinados, cotas de raio rotuladas (`Raio_###`), altura de misturas associada | `NewAlignment`, `NewRadialDimension`, `AssociateElementParameterToFamilyParameter` |
| Visibilidade | Parâmetros sim/não, ocultar em planta, somente nível de detalhe alto, subcategorias | `IS_VISIBLE_PARAM`, `FamilyElementVisibility`, `NewSubcategory` |
| Recortes | Liga vazios ao hospedeiro, impede que cortem a própria esquadria, substitui a abertura retangular nas formas especiais | `SolidSolidCutUtils` |
| Símbolos 2D | Giro em planta e abertura em elevação nas subcategorias de giro | `NewSymbolicCurve` |
| Tipos | Cria todos os tipos com valores completos e remove os tipos do template | `FamilyManager.NewType` |
| Teste de flexão | Ativa cada tipo e regenera, registrando falhas | `FamilyManager.CurrentType` |
| Salvar e carregar | Salva o `.rfa` e carrega no projeto, sobrescrevendo | `SaveAs`, `LoadFamily` |

Cada plano, forma e símbolo é criado em uma transação própria. Se o travamento falhar, a forma é recriada sem travamento e o relatório registra o motivo.

---

## 6. Criador de esquadrias

| Ferramenta | Função |
|---|---|
| Nova janela / porta / painel | Começa uma esquadria em branco do tipo escolhido |
| Começar de | 34 modelos prontos (GRD-*) e os modelos da biblioteca do usuário (★) |
| Dividir em colunas / linhas | Divide a célula selecionada; se o grupo já é dividido na mesma direção, as novas células entram como irmãs |
| Mesclar grupo / Remover célula | Junta um grupo numa célula só ou remove a célula (as vizinhas ocupam o espaço) |
| Igualar medidas / Fixar medida / Tornar proporcional | Controla como o espaço é dividido |
| Correr | Transforma um grupo de colunas em folhas de correr em trilhos alternados |
| Arrastar divisórias | Ajusta as medidas com o mouse (passo de 10 mm) |
| Abertura e preenchimento | Paletas com todos os movimentos e preenchimentos; aplicam-se a todas as células selecionadas (Ctrl+clique) |
| Fundo, divisões, elementos, material | Vidro ou painel atrás de ripas e grades; pinázios; quantidade de ripas/lâminas/barras; material próprio da célula |
| Topo | Reto, arco pleno (com leque de 1, 2, 3 ou 5 raios) ou arco abatido |
| Prévia e validação | Mostra a família real gerada e os erros com a célula indicada |
| Biblioteca | Salva, abre, importa, exporta e exclui modelos `.vetra.json` |

Regras de validação do criador: folhas de porta só em esquadrias do tipo Porta e encostadas no piso; folhas de correr só em grupos de correr; folhas que abrem com tamanho mínimo; medidas fixas que cabem no vão; painel de cortina só com células fixas e topo reto na cortina.

## 7. BIM, tabelas, idioma e unidades

- **Classificação**: `Classificacao_OmniClass` (portas 23-17 11 00, janelas 23-17 13 00, claraboias 23-17 17 00), `Codigo_Uniformat` (C1020 portas internas, B2030 externas, B2020 janelas e parede cortina, B3020 claraboias; também gravado no código de montagem nativo) e `Classificacao_NBR15965` para o código adotado pelo escritório.
- **Identidade nativa**: descrição, fabricante, modelo, URL e resistência ao fogo são preenchidos nos parâmetros do Revit.
- **Parâmetros compartilhados**: dados, identificação, materiais e colunas de tipo são compartilhados, com GUID derivado do nome e do tipo de dado (iguais em qualquer máquina). Isso permite tabelas e etiquetas com `Tipo_Abertura`, `Numero_Folhas`, materiais, vidro, fogo, acústica e transmitância.
- **Idioma e prefixo**: os nomes podem ser criados em português (padrão) ou inglês, com prefixo opcional (ex.: `VT_`). As fórmulas são traduzidas automaticamente.
- **Unidades**: a interface aceita mm, cm, m ou polegadas; o núcleo trabalha sempre em milímetros.
- **Tipo de imóvel**: cada família tem o parâmetro `Usos_Indicados` (incluído nas tabelas) e aparece no filtro "Tipo de imóvel" do gerador.
- **Acessibilidade**: todas as portas têm chapa de proteção contra impacto (40 cm, NBR 9050) e faixa bate-maca opcionais; a porta acessível calcula `Vao_Livre` e marca `Atende_NBR9050`.

## 8. Regras de validação (núcleo)

- Fórmulas só com funções nativas do Revit e sem números decimais (o separador decimal varia com o idioma).
- Unidades coerentes: comprimento com comprimento, condições sim/não, `sqrt` de área etc.
- Sem referências circulares e sem parâmetros inexistentes.
- Cada plano a uma distância não nula do plano base, sempre do mesmo lado em todos os tipos.
- Perfis fechados, sem vértices coincidentes, sem autointerseção, sem inversão entre tipos e com furos dentro do contorno.
- Arcos com raio compatível com a corda; revoluções sem atravessar o eixo; misturas com topo acima da base.
- Valores dentro dos limites mínimo e máximo de cada parâmetro.

---

## 9. Decisões tomadas

- **.NET**: o Revit 2027 usa `net10.0-windows`.
- **Parede cortina**: incluída como componentes (painéis, janelas, portas). O sistema de parede cortina continua sendo o nativo do Revit.
- **Variantes como parâmetros**: lado, sentido, bandeira, tipo de folha, acessórios e quantidades são parâmetros, para reduzir o número de arquivos sem perder modelos.
- **Formas especiais**: oval implementada como oblonga (semicírculos + retas); domo elíptico como domo alongado; domo poligonal como octogonal facetado.
- **Janela de canto**: a ala perpendicular é gerada na família, mas o Revit não recorta automaticamente a segunda parede.
