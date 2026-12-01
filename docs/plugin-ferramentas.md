# Vetra — Ferramentas e funções do plugin

Plugin de add-in para o Revit 2027 que gera **famílias paramétricas reais** (portas, janelas e claraboias) a partir de especificações. Cada família gerada tem planos de referência, parâmetros de instância e de tipo, fórmulas, tipos múltiplos e geometria editável.

Base do catálogo: `docs/catalogo.md`.

---

## 1. Arquitetura

| Projeto | Responsabilidade | Testável sem Revit |
|---|---|---|
| `Vetra.Core` | Especificações (`WindowSpec`, `DoorSpec`, `SkylightSpec`), validação, fórmulas e mapa de parâmetros | Sim |
| `Vetra.Revit` | Criação de famílias, tipos, carregamento e leitura via API do Revit | Não (exige Revit) |
| `Vetra.UI` | Ribbon, janelas WPF e formulários de especificação | Não |
| `Vetra.Tests` | Testes unitários da `Vetra.Core` | Sim |
| `templates/` | Templates `.rft` oficiais e arquivo de parâmetros compartilhados | — |
| `specs/` | Especificações em JSON, versionadas no repositório | — |
| `docs/` | Catálogo e documentação | — |

Especificações em JSON permitem regerar famílias de forma idêntica e rastrear mudanças no Git.

---

## 2. Ribbon (interface no Revit)

Aba **Vetra** com quatro painéis:

### Painel "Gerar"
| Botão | Função |
|---|---|
| **Porta** | Abre o formulário de porta, escolhe a família e gera |
| **Janela** | Abre o formulário de janela, escolhe a família e gera |
| **Claraboia** | Abre o formulário de claraboia, escolhe a família e gera |
| **Gerar a partir de arquivo** | Gera a família a partir de um JSON de especificação |

### Painel "Catálogo"
| Botão | Função |
|---|---|
| **Biblioteca** | Lista todas as famílias do catálogo, com pré-visualização |
| **Tipos em lote** | Cria vários tamanhos em uma família (importa CSV de medidas) |
| **Favoritos** | Marca famílias e tipos usados com frequência |

### Painel "Ferramentas"
| Botão | Função |
|---|---|
| **Editar família** | Lê uma família Vetra existente e reabre o formulário com os valores |
| **Regerar família** | Atualiza uma família existente com uma nova especificação |
| **Validar família** | Checa planos de referência, fórmulas, parâmetros obrigatórios e tipos |
| **Relatório de tipos** | Exporta CSV ou Excel com tipos, dimensões e parâmetros |

### Painel "Configuração"
| Botão | Função |
|---|---|
| **Templates** | Define a pasta dos templates `.rft` |
| **Parâmetros compartilhados** | Cria ou atualiza o arquivo de parâmetros compartilhados do Vetra |
| **Unidades** | Define unidades padrão (mm, cm, m) |

---

## 3. Especificação (modelo de dados)

Campos comuns a todas as famílias:

| Campo | Exemplo | Observação |
|---|---|---|
| `Categoria` | `Porta`, `Janela`, `Claraboia` | Define a categoria Revit |
| `Familia` | `GiroBattente`, `Correr`, `Modular` | Identificador do catálogo (ver `catalogo.md`) |
| `Variante` | `1_folha_direita_para_dentro` | Chave da variante dentro da família |
| `Largura`, `Altura` | `900`, `2100` | Em milímetros |
| `Peitoril` | `1100` | Só para janelas |
| `Inclinacao` | `30` | Só para claraboias |
| `Folhas` | `2` | Número de folhas |
| `Divisoes` | `{linhas: 2, colunas: 3}` | Para grades e módulos |
| `Lado` | `direita`, `esquerda` | Lado de abertura |
| `Sentido` | `dentro`, `fora` | Sentido de abertura |
| `Vidro` | `laminado_6+6` | Tipo de vidro |
| `Material` | `aluminio_anodizado` | Material de moldura |
| `Corta_fogo` | `60` | Minutos, vazio se não aplicável |
| `Acessorios` | `["bandeira_fixa", "tela"]` | Lista de acessórios |
| `Tipos` | `[{"Largura":800,"Altura":2100}, ...]` | Tipos múltiplos na mesma família |

---

## 4. Funções do Vetra.Core

| Função | Entrada → saída | Descrição |
|---|---|---|
| `SpecLoader.FromJson(path)` | arquivo → `Spec` | Lê uma especificação |
| `SpecLoader.ToJson(spec, path)` | `Spec` → arquivo | Grava uma especificação |
| `SpecValidator.Validate(spec)` | `Spec` → lista de erros | Dimensões mínimas e máximas, folhas coerentes com a largura, peitoril e claraboia |
| `CatalogRegistry.Get(familia, variante)` | chave → definição | Busca a definição da família no catálogo |
| `ParameterMap.Build(spec)` | `Spec` → lista de parâmetros | Nomes, tipos e fórmulas dos parâmetros da família |
| `TypeExpander.Expand(spec)` | `Spec` → lista de tipos | Gera os tipos a partir da lista de tamanhos |
| `RoughOpening.Calculate(spec)` | `Spec` → vão de alvenaria | Vão de alvenaria a partir da largura, altura e moldura |

---

## 5. Funções do Vetra.Revit (API)

| Função | Descrição | Classes da API |
|---|---|---|
| `FamilyBuilder.Create(spec)` | Cria o documento da família a partir do template, gera geometria, parâmetros e tipos, e salva o `.rfa` | `Application.NewFamilyDocument`, `Document.SaveAs` |
| `FamilyBuilder.Regenerate(path, spec)` | Reconstrói uma família existente com nova especificação | `Document.OpenDocumentFile`, `FamilyManager` |
| `ReferenceBuilder.Build(doc, spec)` | Cria planos de referência (Left/Right, Front/Back, Center) e as cotas | `FamilyCreate.NewReferencePlane`, `NewDimension` |
| `ParameterBuilder.Apply(doc, params)` | Cria parâmetros de instância e tipo e aplica fórmulas | `FamilyManager.AddParameter`, `SetFormula` |
| `TypeBuilder.AddTypes(doc, types)` | Cria tipos e define os valores de cada um | `FamilyManager.NewType`, `Set` |
| `GeometryBuilder.Extrude(...)` | Extrusões de folha, batente, vidro e moldura | `FamilyCreate.NewExtrusion` |
| `GeometryBuilder.Sweep(...)` | Molduras com perfil contínuo | `FamilyCreate.NewSweep` |
| `GeometryBuilder.Blend(...)` | Formas de transição (arco, cúpula) | `FamilyCreate.NewBlend` |
| `GeometryBuilder.Void(...)` | Abertura na parede ou no telhado | `FamilyCreate.NewVoidForm` |
| `NestedBuilder.Place(...)` | Insere famílias aninhadas (maçaneta, dobradiça, bandeira) | `FamilyCreate.NewFamilyInstance` |
| `SubcategoryBuilder.Apply(...)` | Cria subcategorias de moldura, vidro e folha | `Category.SubCategories` |
| `FamilyLoader.LoadIntoProject(path)` | Carrega a família no projeto e ativa o tipo | `Document.LoadFamily`, `FamilySymbol.Activate` |
| `FamilyReader.ReadSpec(doc)` | Lê uma família Vetra e devolve a especificação | `FamilyManager.Types`, `Parameters` |
| `FamilyValidator.Check(doc)` | Verifica planos, fórmulas, tipos e parâmetros obrigatórios | `FamilyManager`, `FamilyType` |
| `TypeReporter.Export(doc, path)` | Gera relatório de tipos em CSV | `FamilyManager.Types` |
| `SharedParamsManager.Ensure(path)` | Cria ou atualiza o arquivo de parâmetros compartilhados | `SharedParameterFile` |

---

## 6. Regras de validação

- Largura e altura dentro dos limites da família (por exemplo, porta de 600 a 1.200 mm)
- Número de folhas compatível com a largura (folha mínima e máxima)
- Peitoril maior ou igual a zero (janelas)
- Inclinação entre 0° e 90° (claraboias)
- Corta-fogo somente com valores aceitos (30, 60, 90)
- Vidro compatível com o uso (temperado obrigatório em porta de vidro frameless)
- Nomes de planos de referência obrigatórios (Left, Right, Front, Back, Center)

---

## 7. Fases de implementação

| Fase | Conteúdo | Ferramentas |
|---|---|---|
| **1** | Núcleo, especificação, validador, porta de giro (1 e 2 folhas) | Vetra.Core, FamilyBuilder, ParameterBuilder, Painel Gerar |
| **2** | Janelas de correr, giro, maxim-ar, fixa, basculante | GeometryBuilder, Biblioteca |
| **3** | Claraboias: fixa, basculante, de abrir, modular | RoofWindows, GeometryBuilder.Void |
| **4** | Variantes complexas: pivô, oscilo-batente, sanfonada, seccional, formas especiais | Sweep, Blend, NestedBuilder |
| **5** | Ferramentas de manutenção: Editar, Regerar, Validar, Relatório, Lote | FamilyReader, FamilyValidator, TypeReporter |

O catálogo cobre todas as famílias desde o início. A implementação segue as fases acima, porque cada família exige geometria e testes próprios no Revit.

---

## 8. Decisões pendentes

- Versão do .NET do Revit 2027 (define o `.csproj`)
- Templates `.rft` a usar para claraboias (janela em telhado ou genérico)
- Se o sistema de fachada cortina entra nesta versão
- Se o Vetra será só uso interno ou distribuído (impacta licenças e marcas)
